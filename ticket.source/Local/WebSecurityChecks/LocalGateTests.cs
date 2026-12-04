using DataAccess.Ticket.DAO;
using Model.AppCheckIn;
using Moq;
using Service.AppCheckIn.Services;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace WebSecurityChecks;

public sealed class LocalGateTests
{
    [Theory]
    [InlineData("customer-jwt")]
    [InlineData("")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Customer_and_malformed_tokens_never_reach_staff_DAO(string token)
    {
        var result = await new LocalGateService(new Mock<ILocalGateDAO>(MockBehavior.Strict).Object).ExecuteAsync(LocalGateOperation.Schedules, token, new(), 1, CancellationToken.None);
        Assert.Equal(401, result.HttpStatus);
        Assert.Null(result.Result.Data);
        Assert.Contains("\"Data\":null", System.Text.Json.JsonSerializer.Serialize(result.Result));
    }

    [Fact]
    public async Task Confirm_requires_idempotency_key_and_exact_local_QR_format()
    {
        var service = new LocalGateService(new Mock<ILocalGateDAO>(MockBehavior.Strict).Object);
        var result = await service.ExecuteAsync(LocalGateOperation.Confirm, new string('a', 43), new() { ScheduleId = 1, QRCode = "LW1-" + new string('A', 40) }, 1, CancellationToken.None);
        Assert.Equal(400, result.HttpStatus);
        result = await service.ExecuteAsync(LocalGateOperation.Validate, new string('a', 43), new() { ScheduleId = 1, QRCode = "https://external.invalid/qr" }, 1, CancellationToken.None);
        Assert.Equal(400, result.HttpStatus);
    }

    [Fact]
    public async Task Staff_session_stores_hash_while_plain_bearer_is_only_returned_to_server_caller()
    {
        var dao = new Mock<ILocalGateDAO>(MockBehavior.Strict);
        var password = "Synthetic staff password";
        var stamp = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(password))).ToLowerInvariant();
        dao.Setup(x => x.FindCredentialAsync("staff", It.IsAny<CancellationToken>())).ReturnsAsync((7, stamp));
        string? stored = null;
        dao.Setup(x => x.ExecuteAsync(LocalGateOperation.CreateSession, It.IsAny<string>(), 0, "", Guid.Empty, 1, 7, stamp, It.IsAny<CancellationToken>()))
            .Callback<LocalGateOperation, string, int, string, Guid, int, int, string, CancellationToken>((_, hash, _, _, _, _, _, _, _) => stored = hash)
            .ReturnsAsync((200, 1, "Success", "{\"ExpiresAtUtc\":\"2026-11-09T08:00:00Z\"}"));
        var result = await new LocalGateService(dao.Object).LoginAsync(new() { Username = "staff", Password = password }, CancellationToken.None);
        var token = result.Result.Data!.Value.GetProperty("AccessToken").GetString()!;
        Assert.Equal(43, token.Length);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(token))), stored);
        Assert.DoesNotContain(password, result.Result.Data.Value.GetRawText());
    }

    [Fact]
    public async Task Wrong_staff_password_does_not_create_session()
    {
        var dao = new Mock<ILocalGateDAO>(MockBehavior.Strict);
        dao.Setup(x => x.FindCredentialAsync("staff", It.IsAny<CancellationToken>())).ReturnsAsync((7, new string('0', 32)));
        var result = await new LocalGateService(dao.Object).LoginAsync(new() { Username = "staff", Password = "wrong" }, CancellationToken.None);
        Assert.Equal(401, result.HttpStatus);
    }
}
