using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Model.Admin;
using Moq;
using Service.Admin.Service;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace OperationsChecks;

public class VenueOperationsTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(-5)]
    public void LocalCombinedSaveUsesOneAtomicMutationAndPropagatesOutcome(int code)
    {
        var original = Config.configuration;
        try
        {
            Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = "true" }).Build();
            var dao = new Mock<IVenueDAO>(MockBehavior.Strict);
            dao.Setup(x => x.Save(It.Is<VenueSaveData>(r => r.VenueID == 7 && r.VenueName == "New name" && r.VenueAddr == "New address" && r.Status == "PAUSED" && r.Note == null && r.UpdatedBy == "actor")))
                .Returns(new VenueResult { ResponseCode = code, ResponseMessage = "atomic outcome", NewVenueID = 7 });
            var result = new VenueService(dao.Object).Save(new VenueSaveRequest { VenueID = 7, VenueName = " New name ", VenueAddr = " New address ", Status = "PAUSED", UpdatedBy = "actor" });
            Assert.Equal(code, result.ResponseCode);
            Assert.Equal("atomic outcome", result.Description);
            Assert.NotEqual("VENUE_METADATA_SAVED", result.Extend);
            dao.Verify(x => x.Save(It.IsAny<VenueSaveData>()), Times.Once());
            dao.VerifyNoOtherCalls();
        }
        finally
        {
            Config.configuration = original;
        }
    }

    [Theory]
    [InlineData("ACTIVE", true, 0, true)]
    [InlineData("PAUSED", true, 0, true)]
    [InlineData("ACTIVE", false, 0, false)]
    [InlineData("INACTIVE", false, 0, true)]
    [InlineData("INACTIVE", true, 1, false)]
    public void LocalDeleteRequiresNoHallsAndKeepsRemoteStatusRule(string status, bool local, int halls, bool permitted)
    {
        var original = Config.configuration;
        try
        {
            Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = local.ToString() }).Build();
            var dao = new Mock<IVenueDAO>(MockBehavior.Strict);
            dao.Setup(x => x.GetById(7)).Returns(new VenueResult
            {
                ResponseCode = 1,
                Venues = [new VenueDto { VenueID = 7, Status = status, TotalHalls = halls }]
            });
            if (permitted)
            {
                dao.Setup(x => x.Delete(7, "actor")).Returns(new VenueResult { ResponseCode = -3, ResponseMessage = "A hall was concurrently attached" });
            }
            var result = new VenueService(dao.Object).Delete(new VenueIdRequest { VenueID = 7, UpdatedBy = "actor" });
            Assert.True(result.ResponseCode < 0);
            if (permitted)
            {
                Assert.Equal(-3, result.ResponseCode);
            }
            dao.Verify(x => x.Delete(It.IsAny<int>(), It.IsAny<string?>()), permitted ? Times.Once() : Times.Never());
            dao.VerifyAll();
        }
        finally
        {
            Config.configuration = original;
        }
    }
}
