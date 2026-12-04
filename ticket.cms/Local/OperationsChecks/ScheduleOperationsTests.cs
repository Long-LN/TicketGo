using APIClient.LibraryAPIs.IAPIClient;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Redis;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Model.Admin;
using Moq;
using Service.Admin.Service;
using Xunit;

namespace OperationsChecks;

public class ScheduleOperationsTests
{
    [Theory]
    [InlineData("CANCELED", "Owned reason", true)]
    [InlineData("CANCELED", " ", false)]
    [InlineData("OPEN_SALE", null, true)]
    [InlineData("PAUSED", null, true)]
    [InlineData("RUNNING", null, false)]
    public async Task LocalStatusUsesOnlyAtomicScheduleDaoAndNeverFinancialOrNotificationServices(string status, string? reason, bool valid)
    {
        var original = Config.configuration;
        try
        {
            Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Ticket:Local:Enabled"] = "true" }).Build();
            var dao = new Mock<IScheduleDAO>(MockBehavior.Strict);
            var cache = new Mock<IServiceRedis>(MockBehavior.Strict);
            var orders = new Mock<IOrderDAO>(MockBehavior.Strict);
            var otp = new Mock<ISendOTPClient>(MockBehavior.Strict);
            var contacts = new Mock<IContactDAO>(MockBehavior.Strict);
            if (valid)
            {
                dao.Setup(x => x.ChangeStatus(It.Is<ChangeScheduleStatusRequest>(r => r.ScheduleID == 7 && r.Status == status && r.CancelReason == reason && r.ModifiedBy == "actor")))
                    .Returns(new ScheduleActionResponse { ResponseCode = -2, ResponseMessage = "atomic policy outcome" });
            }
            var service = new ScheduleService(dao.Object, cache.Object, orders.Object, otp.Object, contacts.Object);
            var response = await service.ChangeStatus(new ScheduleChangeStatus_RequestData { ScheduleID = 7, Status = status, CancelReason = reason, ModifiedBy = "actor" });
            Assert.True(response.ResponseCode < 0);
            if (valid)
            {
                Assert.Equal(-2, response.ResponseCode);
                Assert.Equal("atomic policy outcome", response.Description);
            }
            dao.Verify(x => x.ChangeStatus(It.IsAny<ChangeScheduleStatusRequest>()), valid ? Times.Once() : Times.Never());
            dao.VerifyNoOtherCalls();
            cache.VerifyNoOtherCalls();
            orders.VerifyNoOtherCalls();
            otp.VerifyNoOtherCalls();
            contacts.VerifyNoOtherCalls();
        }
        finally
        {
            Config.configuration = original;
        }
    }
}
