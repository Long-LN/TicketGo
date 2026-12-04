using APIClient.LibraryAPIs.IAPIClient;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Model.Admin;
using Moq;
using Service.Admin.Helper;
using Service.Admin.Service;
using Xunit;

namespace OperationsChecks;

public class TicketOperationsTests
{
    [Theory]
    [InlineData("Owned reason", true)]
    [InlineData(" ", false)]
    public async Task OperationalRevocationUsesOnlyAtomicTicketDao(string reason, bool valid)
    {
        var previous = Config.configuration;
        try
        {
            Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = "true" }).Build();
            var tickets = new Mock<ITicketDAO>(MockBehavior.Strict);
            var contacts = new Mock<IContactDAO>(MockBehavior.Strict);
            var orders = new Mock<IOrderDAO>(MockBehavior.Strict);
            var email = new Mock<ITicketCancelEmailService>(MockBehavior.Strict);
            if (valid)
            {
                tickets.Setup(x => x.RevokeTicket(It.Is<RevokeTicketRequest>(r => r.TicketId == 7 && r.Reason == reason && r.CreatedBy == "actor" && r.ActionType == "REVOKE" && r.Source == "CMS"))).Returns(new BaseActionResponse { ResponseCode = -2, ResponseMessage = "Atomic policy result" });
            }
            var response = await new TicketService(tickets.Object, contacts.Object, orders.Object, email.Object).RevokeTicketLocal(new TicketRevokeLocal_RequestData { TicketId = 7, Reason = reason, ActionBy = "actor" });
            Assert.True(response.ResponseCode < 0);
            if (valid)
            {
                Assert.Equal("Atomic policy result", response.Description);
                tickets.VerifyAll();
            }
            else
            {
                tickets.VerifyNoOtherCalls();
            }
        }
        finally
        {
            Config.configuration = previous;
        }
    }

    [Fact]
    public async Task LocalFinancialCancelAndRefundStopBeforeAnyDaoGatewayOrEmail()
    {
        var previous = Config.configuration;
        try
        {
            Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = "true" }).Build();
            var tickets = new Mock<ITicketDAO>(MockBehavior.Strict);
            var contacts = new Mock<IContactDAO>(MockBehavior.Strict);
            var orders = new Mock<IOrderDAO>(MockBehavior.Strict);
            var email = new Mock<ITicketCancelEmailService>(MockBehavior.Strict);
            var service = new TicketService(tickets.Object, contacts.Object, orders.Object, email.Object);
            Assert.True((await service.CancelTicket(new TicketCancel_RequestData { OrderId = 7, Reason = "Owned reason" })).ResponseCode < 0);
            Assert.True((await service.RefundFailedTicket(new TicketRefundFailed_RequestData { OrderId = 7, Reason = "Owned reason" })).ResponseCode < 0);
        }
        finally
        {
            Config.configuration = previous;
        }
    }
}
