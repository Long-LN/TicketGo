using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.Admin;
using Moq;
using Newtonsoft.Json;
using Service.Admin.Service;
using Xunit;

namespace Security.Tests;

public class HallSeatSafetyTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("{}", false)]
    [InlineData("{\"OriginalSeatKeys\":[\"A:1\",\"A:2\"],\"RemovedSeatKeys\":[]}", false)]
    [InlineData("{\"OriginalSeatKeys\":[\"A:1\"],\"RemovedSeatKeys\":[]}", false)]
    [InlineData("{\"OriginalSeatKeys\":[\"A:1\",\"A:2\"],\"RemovedSeatKeys\":[\"A:2\"]}", true)]
    [InlineData("{\"OriginalSeatKeys\":[\"A:1\",\"A:2\"],\"RemovedSeatKeys\":[],\"ReplacementSeatKeys\":[\"A:1\"]}", true)]
    [InlineData("{\"OriginalSeatKeys\":[\"A:1\",\"A:2\"],\"RemovedSeatKeys\":[],\"ReplacementSeatKeys\":[\"A:1\",\"A:3\"]}", false)]
    [InlineData("{\"OriginalSeatKeys\":[\"A:1\",\"A:2\"],\"RemovedSeatKeys\":[\"A:3\"]}", false)]
    [InlineData("{\"OriginalSeatKeys\":[\"A:1\",\"A:2\"],\"RemovedSeatKeys\":[],\"ReplacementSeatKeys\":[]}", false)]
    public async Task GuardRejectsUnintendedSubsetsBeforeAnyWriteAndAllowsDeliberateChanges(string? intent, bool accepted)
    {
        var dao = new Mock<ISystemManageDAO>(MockBehavior.Strict);
        var code = 1;
        var message = "read-ok";
        dao.Setup(x => x.HallManage_GetById(42, It.IsAny<string>(), out code, out message))
            .Returns(new HallManageDetail { HallId = 42, StoredStatus = "UNUSED", SeatMapJson = "[{\"RowName\":\"A\",\"SeatNumber\":1},{\"RowName\":\"A\",\"SeatNumber\":2}]" });
        var calls = new List<string>();
        if (accepted)
        {
            dao.Setup(x => x.Hall_Save_Wizard(It.IsAny<HallSaveWizard_DbReq>(), It.IsAny<string>(), out It.Ref<int>.IsAny))
                .Returns((HallSaveWizard_DbReq request, string logId, out int id) =>
                {
                    calls.Add("metadata");
                    Assert.Equal(1, request.Capacity);
                    id = 42;
                    return new BaseActionResponse { ResponseCode = 1 };
                });
            dao.Setup(x => x.Hall_ImportSeatMap(It.IsAny<HallImportSeatMap_DbReq>(), It.IsAny<string>()))
                .Returns((HallImportSeatMap_DbReq request, string logId) =>
                {
                    Assert.Equal(new[] { "metadata" }, calls);
                    calls.Add("seats");
                    Assert.Equal("SAVE", request.Mode);
                    return new BaseActionResponse { ResponseCode = 1 };
                });
        }
        var result = await new SystemManageService(dao.Object).HallManage_Update(new()
        {
            HallId = 42, VenueId = 7, HallName = "Hall", Scale = "330 seats", Capacity = 1, SeatTypesJson = "[]",
            SeatsJson = "[{\"RowName\":\"A\",\"SeatNumber\":1}]", SeatMapEditIntentJson = intent, UpdatedBy = "editor"
        });
        if (accepted)
        {
            Assert.True(result.ResponseCode > 0);
            Assert.Equal(new[] { "metadata", "seats" }, calls);
        }
        else
        {
            Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, result.ResponseCode);
            Assert.Equal("HALL_METADATA_NOT_PERSISTED", result.Extend);
            Assert.Empty(calls);
        }
        dao.VerifyAll();
        dao.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null, 1, "[{\"RowName\":\"A\",\"SeatNumber\":1}]")]
    [InlineData("[]", 0, "[]")]
    [InlineData("[]", 2, "[{\"RowName\":\"A\",\"SeatNumber\":1}]")]
    [InlineData("[]", 1, "{broken")]
    public async Task UnverifiableReadEmptyDraftAndCapacityMismatchCannotWrite(string? original, int capacity, string seats)
    {
        var dao = new Mock<ISystemManageDAO>(MockBehavior.Strict);
        var code = 1;
        var message = "read-ok";
        dao.Setup(x => x.HallManage_GetById(42, It.IsAny<string>(), out code, out message))
            .Returns(new HallManageDetail { HallId = 42, StoredStatus = "UNUSED", SeatMapJson = original });
        var result = await new SystemManageService(dao.Object).HallManage_Update(new()
        {
            HallId = 42, VenueId = 7, HallName = "Hall", Scale = "330 seats", Capacity = capacity,
            SeatsJson = seats, SeatTypesJson = "[]", SeatMapEditIntentJson = JsonConvert.SerializeObject(new { OriginalSeatKeys = Array.Empty<string>(), RemovedSeatKeys = Array.Empty<string>() })
        });
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, result.ResponseCode);
        dao.VerifyAll();
        dao.VerifyNoOtherCalls();
    }
}
