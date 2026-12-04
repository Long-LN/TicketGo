using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils.Payments;
using Model.HomePage;
using Moq;
using Service.HomePage.Service;
using System.Text.Json;
using Xunit;

namespace WebSecurityChecks;

public sealed class LocalVnpayTests
{
    private static readonly byte[] FixtureKey = Enumerable.Range(0, 32).Select(value => (byte)value).ToArray();
    private static readonly VnpayProtocol Protocol = new(FixtureKey);

    [Theory]
    [InlineData(0, "00000000-0000-0000-0000-000000000001")]
    [InlineData(7, "bad-session")]
    public async Task Invalid_owner_identity_never_reaches_VNPAY_DAO(int userId, string session)
    {
        var dao = new Mock<ILocalVnpayDAO>(MockBehavior.Strict);
        var result = await new LocalVnpayService(dao.Object, Protocol).AttemptAsync(userId, session, Guid.NewGuid(), null, CancellationToken.None);
        Assert.Equal(401, result.HttpStatus);
        Assert.Null(result.Result.Data);
    }

    [Fact]
    public async Task Prepare_requires_idempotency_key_before_DAO()
    {
        var result = await new LocalVnpayService(new Mock<ILocalVnpayDAO>(MockBehavior.Strict).Object, Protocol)
            .AttemptAsync(1, Guid.NewGuid().ToString(), Guid.NewGuid(), new() { Revision = 1 }, CancellationToken.None);
        Assert.Equal(400, result.HttpStatus);
    }

    [Theory]
    [InlineData(401, -8102)]
    [InlineData(403, -403)]
    [InlineData(404, -404)]
    [InlineData(409, -1)]
    public async Task Denials_preserve_status_without_dependency_payload(int status, int code)
    {
        var dao = new Mock<ILocalVnpayDAO>();
        dao.Setup(x => x.AttemptAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<long>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((status, code, "Denied", "{\"TxnRef\":\"private\"}"));
        var result = await new LocalVnpayService(dao.Object, Protocol).AttemptAsync(1, Guid.NewGuid().ToString(), Guid.NewGuid(), null, CancellationToken.None);
        Assert.Equal(status, result.HttpStatus);
        Assert.Equal(code, result.Result.ResponseCode);
        Assert.Null(result.Result.Data);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_prepare_can_expose_signed_query(bool prepare)
    {
        var orderId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var data = new LocalVnpayAttempt { OrderId = orderId, AttemptId = Guid.NewGuid(), TxnRef = "OFFLINETEST1", AmountVnd = 100,
            Mode = "VNPAY_OFFLINE", CanPrepare = true, CreatedAtUtc = now, ExpiresAtUtc = now.AddMinutes(5), SignedQuery = "untrusted dependency signature" };
        var dao = new Mock<ILocalVnpayDAO>();
        dao.Setup(x => x.AttemptAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<long>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((200, 1, "Success", JsonSerializer.Serialize(data)));
        var result = await new LocalVnpayService(dao.Object, Protocol).AttemptAsync(1, Guid.NewGuid().ToString(), orderId,
            prepare ? new() { RequestId = Guid.NewGuid(), Revision = 1 } : null, CancellationToken.None);
        Assert.Equal(200, result.HttpStatus);
        if (prepare)
        {
            Assert.Contains("vnp_Amount=10000", result.Result.Data.SignedQuery);
            Assert.DoesNotContain("untrusted", result.Result.Data.SignedQuery);
        }
        else
        {
            Assert.Null(result.Result.Data.SignedQuery);
        }
    }

    [Fact]
    public async Task Invalid_signature_never_reaches_receipt_DAO()
    {
        var result = await new LocalVnpayService(new Mock<ILocalVnpayDAO>(MockBehavior.Strict).Object, Protocol)
            .ReceiveIpnAsync("vnp_Amount=100&vnp_SecureHash=bad", CancellationToken.None);
        Assert.Equal("97", result.RspCode);
    }

    [Fact]
    public async Task Valid_signature_maps_only_verified_fields_to_receipt_DAO()
    {
        var vectorPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../VnpayOfflineChecks/offline-vectors.json"));
        using var vector = JsonDocument.Parse(File.ReadAllText(vectorPath));
        var query = vector.RootElement.GetProperty("notification").GetProperty("query").GetString()!;
        var dao = new Mock<ILocalVnpayDAO>(MockBehavior.Strict);
        dao.Setup(x => x.RecordReceiptAsync(It.Is<LocalVnpayReceiptRecord>(value => value.MerchantCode == "OFFLINE1" && value.AmountMinor == 12500000
            && value.TxnRef == "OFFLINE20261110001" && value.TransactionNo == "1000001" && value.PayloadHash.Length == 64
            && value.PayDateUtc == new DateTime(2026, 11, 10, 17, 1, 0)), It.IsAny<CancellationToken>())).ReturnsAsync(("00", "Offline receipt recorded"));
        var result = await new LocalVnpayService(dao.Object, Protocol).ReceiveIpnAsync(query, CancellationToken.None);
        Assert.Equal("00", result.RspCode);
        dao.VerifyAll();
    }

    [Fact]
    public async Task Missing_success_payload_is_dependency_failure()
    {
        var dao = new Mock<ILocalVnpayDAO>();
        dao.Setup(x => x.AttemptAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<long>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((200, 1, "Success", "null"));
        var result = await new LocalVnpayService(dao.Object, Protocol).AttemptAsync(1, Guid.NewGuid().ToString(), Guid.NewGuid(), null, CancellationToken.None);
        Assert.Equal(503, result.HttpStatus);
    }

    [Theory]
    [InlineData("\"AmountVnd\":1")]
    [InlineData("\"AutoIssueEnabled\":true")]
    [InlineData("\"Source\":\"VNPAY_OFFLINE_AUTO\"")]
    [InlineData("\"ReturnUrl\":\"http://localhost:5613\"")]
    public void Customer_payload_cannot_choose_money_issuance_source_or_return_url(string extraField)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<LocalVnpayPrepareRequest>("{\"RequestId\":\"00000000-0000-0000-0000-000000000001\",\"Revision\":1," + extraField + "}"));
    }

    [Theory]
    [InlineData(null, "Development", true)]
    [InlineData("false", "Development", true)]
    [InlineData("true", "Production", true)]
    [InlineData("true", "Development", false)]
    public async Task Disabled_or_nonlocal_routes_do_not_resolve_payment_services(string? flag, string environmentName, bool local)
    {
        var configuration = new Microsoft.Extensions.Configuration.ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ticket:Local:Enabled"] = local.ToString(),
            ["Ticket:Local:SeatHoldsEnabled"] = "true",
            ["Ticket:Local:VnpayAutoIssueEnabled"] = "true",
            ["Ticket:Local:VnpayOfflineEnabled"] = flag
        }).Build();
        var environment = new Mock<Microsoft.Extensions.Hosting.IHostEnvironment>();
        environment.SetupGet(value => value.EnvironmentName).Returns(environmentName);
        var api = new APIs.HomePage.Controllers.LocalVnpayController(configuration, environment.Object);
        Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(await api.Ipn(CancellationToken.None));
        var web = new WEB.Ticket.Controllers.LocalVnpayController(configuration, environment.Object);
        Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(web.Return());
    }
}
