using APIClient.Ticket.CDN.IAPIClient;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Model.Admin;
using Moq;
using Service.Admin.Service;
using Xunit;

namespace OperationsChecks;

public class HallOperationsTests
{
    [Theory]
    [InlineData(false, 1, "Valid", null, false)]
    [InlineData(true, 0, "Valid", null, false)]
    [InlineData(true, 1, " ", null, false)]
    [InlineData(true, 1, "Valid", "valid", true)]
    public void MetadataUpdateIsLocalAndNeverCallsStructuralMutations(bool local, int id, string name, string? note, bool valid)
    {
        var original = Config.configuration;
        try
        {
            Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = local.ToString() }).Build();
            var dao = new Mock<ISystemManageDAO>(MockBehavior.Strict);
            var media = new Mock<IMediaClient>(MockBehavior.Strict);
            if (valid)
            {
                dao.Setup(x => x.Hall_UpdateMetadataLocal(id, name, note, "actor"))
                    .Returns(new BaseActionResponse { ResponseCode = -4, ResponseMessage = "duplicate" });
            }
            var result = new SystemManageService(dao.Object, media.Object).HallManage_UpdateMetadataLocal(new HallMetadataRequest
            {
                HallId = id, HallName = name, Note = note, UpdatedBy = "actor"
            });
            Assert.True(result.ResponseCode < 0);
            if (valid)
            {
                Assert.Equal(-4, result.ResponseCode);
                Assert.Equal("duplicate", result.Description);
            }
            dao.Verify(x => x.Hall_UpdateMetadataLocal(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>()), valid ? Times.Once() : Times.Never());
            dao.VerifyAll();
            media.VerifyNoOtherCalls();
        }
        finally
        {
            Config.configuration = original;
        }
    }
}
