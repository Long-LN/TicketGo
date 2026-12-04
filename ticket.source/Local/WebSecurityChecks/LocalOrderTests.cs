using DataAccess.Ticket.DAO;
using Model.HomePage;
using Moq;
using Service.HomePage.Service;
using Xunit;

namespace WebSecurityChecks;

public sealed class LocalOrderTests
{
    [Theory]
    [InlineData(0, "00000000-0000-0000-0000-000000000000")]
    [InlineData(1, "not-a-session")]
    public async Task Invalid_owner_identity_never_reaches_order_DAO(int userId, string session)
    {
        var dao = new Mock<ILocalOrderDAO>(MockBehavior.Strict);
        var result = await new LocalOrderService(dao.Object).ExecuteAsync(LocalOrderOperation.Create, userId, session,
            new() { HoldId = Guid.NewGuid(), RequestId = Guid.NewGuid() }, CancellationToken.None);
        Assert.Equal(401, result.HttpStatus);
        Assert.Null(result.Result.Data);
    }

    [Theory]
    [InlineData(401, -8102)]
    [InlineData(403, -403)]
    [InlineData(404, -404)]
    [InlineData(409, -1)]
    public async Task Order_errors_keep_status_and_never_copy_dependency_payload(int http, int code)
    {
        var dao = new Mock<ILocalOrderDAO>();
        dao.Setup(x => x.ExecuteAsync(It.IsAny<LocalOrderOperation>(), 7, It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<long>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((http, code, "Denied", "{\"CustomerName\":\"private\"}"));
        var result = await new LocalOrderService(dao.Object).ExecuteAsync(LocalOrderOperation.Get, 7, Guid.NewGuid().ToString(), new() { OrderId = Guid.NewGuid() }, CancellationToken.None);
        Assert.Equal(http, result.HttpStatus);
        Assert.Equal(code, result.Result.ResponseCode);
        Assert.Null(result.Result.Data);
    }

    [Fact]
    public async Task Malformed_success_is_dependency_failure_instead_of_empty_order()
    {
        var dao = new Mock<ILocalOrderDAO>();
        dao.Setup(x => x.ExecuteAsync(It.IsAny<LocalOrderOperation>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<long>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((200, 1, "Success", "null"));
        var result = await new LocalOrderService(dao.Object).ExecuteAsync(LocalOrderOperation.Get, 7, Guid.NewGuid().ToString(), new() { OrderId = Guid.NewGuid() }, CancellationToken.None);
        Assert.Equal(503, result.HttpStatus);
        Assert.Null(result.Result.Data);
    }

    [Fact]
    public async Task Pending_cancellation_requires_an_idempotency_key_before_DAO()
    {
        var result = await new LocalOrderService(new Mock<ILocalOrderDAO>(MockBehavior.Strict).Object).ExecuteAsync(LocalOrderOperation.Cancel, 7, Guid.NewGuid().ToString(), new() { OrderId = Guid.NewGuid() }, CancellationToken.None);
        Assert.Equal(400, result.HttpStatus);
    }

    [Fact]
    public async Task Cancellation_is_propagated_to_caller()
    {
        using var source = new CancellationTokenSource(); source.Cancel();
        var dao = new Mock<ILocalOrderDAO>();
        dao.Setup(x => x.ExecuteAsync(It.IsAny<LocalOrderOperation>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<long>(), It.IsAny<int>(), source.Token))
            .ThrowsAsync(new OperationCanceledException(source.Token));
        await Assert.ThrowsAsync<OperationCanceledException>(() => new LocalOrderService(dao.Object).ListAsync(7, Guid.NewGuid().ToString(), 1, source.Token));
    }
}
