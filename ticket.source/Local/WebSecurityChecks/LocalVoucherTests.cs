using DataAccess.Ticket.DAO;
using Model.HomePage;
using Moq;
using Service.HomePage.Service;
using Xunit;

namespace WebSecurityChecks;

public sealed class LocalVoucherTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("true", "false")]
    [InlineData("false", "true")]
    public async Task Closed_feature_rejects_preview_and_coupon_order_before_DAO(string? local, string? enabled)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>
        {
            ["Ticket:Local:Enabled"] = local, ["Ticket:Local:VouchersEnabled"] = enabled
        }).Build();
        var service = new LocalOrderService(new Mock<ILocalOrderDAO>(MockBehavior.Strict).Object, configuration);
        var request = new LocalOrderRequest { HoldId = Guid.NewGuid(), RequestId = Guid.NewGuid(), VoucherCode = "TEST" };
        Assert.Equal(404, (await service.PreviewVoucherAsync(1, Guid.NewGuid().ToString(), request, CancellationToken.None)).HttpStatus);
        Assert.Equal(404, (await service.ExecuteAsync(LocalOrderOperation.Create, 1, Guid.NewGuid().ToString(), request, CancellationToken.None)).HttpStatus);
    }

    [Theory]
    [InlineData(0, "TEST", 401)]
    [InlineData(1, "<script>", 400)]
    [InlineData(1, "", 400)]
    public async Task Invalid_identity_or_code_does_not_query_voucher(int owner, string code, int expected)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>
        {
            ["Ticket:Local:Enabled"] = "true", ["Ticket:Local:VouchersEnabled"] = "true"
        }).Build();
        var service = new LocalOrderService(new Mock<ILocalOrderDAO>(MockBehavior.Strict).Object, config);
        var result = await service.PreviewVoucherAsync(owner, Guid.NewGuid().ToString(), new() { HoldId = Guid.NewGuid(), VoucherCode = code }, CancellationToken.None);
        Assert.Equal(expected, result.HttpStatus);
    }

    [Fact]
    public async Task Preview_keeps_server_amounts_and_does_not_call_create()
    {
        var hold = Guid.NewGuid(); var session = Guid.NewGuid().ToString();
        var dao = new Mock<ILocalOrderDAO>(MockBehavior.Strict);
        dao.Setup(x => x.VoucherAsync(true, 7, session, hold, Guid.Empty, 3, "SAVE50", CancellationToken.None))
            .ReturnsAsync((200, 1, "Preview", "{\"SubtotalAmount\":101,\"DiscountAmount\":51,\"TotalAmount\":50,\"VoucherCode\":\"SAVE50\"}"));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>
        {
            ["Ticket:Local:Enabled"] = "true", ["Ticket:Local:VouchersEnabled"] = "true"
        }).Build();
        var result = await new LocalOrderService(dao.Object, config).PreviewVoucherAsync(7, session, new() { HoldId = hold, Revision = 3, VoucherCode = " save50 " }, CancellationToken.None);
        Assert.Equal(200, result.HttpStatus);
        Assert.Equal(101, result.Result.Data.SubtotalAmount);
        Assert.Equal(51, result.Result.Data.DiscountAmount);
        Assert.Equal(50, result.Result.Data.TotalAmount);
        dao.VerifyAll();
    }
}
