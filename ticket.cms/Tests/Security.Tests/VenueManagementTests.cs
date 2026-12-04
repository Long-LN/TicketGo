using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Model.Admin;
using Moq;
using Service.Admin.Service;
using Xunit;
namespace Security.Tests;

public class VenueManagementTests
{
    private static VenueResult Existing(string status, int halls, string? note = null)
    {
        return new()
        {
            ResponseCode = 1, ResponseMessage = "read", Venues = new() { new() { VenueID = 7, Status = status, TotalHalls = halls, Note = note, CanDelete = "1" } }
        };
    }

    [Theory]
    [InlineData("ACTIVE", 0, false)]
    [InlineData("PAUSED", 0, false)]
    [InlineData("INACTIVE", 1, false)]
    [InlineData("INACTIVE", 0, true)]
    public void DeleteUsesStatusAndHallCountInsteadOfRawFlag(string status, int halls, bool allowed)
    {
        var dao = new Mock<IVenueDAO>(MockBehavior.Strict);
        var current = Existing(status, halls);
        current.Venues[0].CanDelete = allowed ? "0" : "1";
        dao.Setup(x => x.GetById(7)).Returns(current);
        if (allowed)
        {
            dao.Setup(x => x.Delete(7, "admin")).Returns(new VenueResult { ResponseCode = -3, ResponseMessage = "concurrent hall added" });
        }
        var result = new VenueService(dao.Object).Delete(new() { VenueID = 7, UpdatedBy = "admin" });
        Assert.True(result.ResponseCode < 0);
        if (allowed) { Assert.Equal(-3, result.ResponseCode); Assert.Equal("concurrent hall added", result.Description); }
        dao.Verify(x => x.Delete(It.IsAny<int>(), It.IsAny<string?>()), allowed ? Times.Once() : Times.Never());
    }

    [Fact]
    public void MetadataEditPreservesHiddenNoteAndStoredStatus()
    {
        var dao = new Mock<IVenueDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetById(7)).Returns(Existing("PAUSED", 2, "keep this note"));
        dao.Setup(x => x.Save(It.Is<VenueSaveData>(r => r.VenueID == 7 && r.Note == "keep this note" && r.Status == "PAUSED" && r.VenueName == "New name" && r.VenueAddr == "New address")))
            .Returns(new VenueResult { ResponseCode = 1, ResponseMessage = "saved", NewVenueID = 7 });
        var result = new VenueService(dao.Object).Save(new() { VenueID = 7, VenueName = "New name", VenueAddr = "New address", Status = "PAUSED" });
        Assert.Equal(1, result.ResponseCode); Assert.Equal("saved", result.Description); Assert.Equal(7, result.Data.NewVenueID);
        dao.VerifyAll();
        dao.Verify(x => x.ChangeStatus(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string?>()), Times.Never());
    }

    [Theory]
    [InlineData("ACTIVE", "PAUSED")]
    [InlineData("PAUSED", "ACTIVE")]
    [InlineData("ACTIVE", "INACTIVE")]
    public void StatusOnlySkipsMetadataSave(string current, string target)
    {
        var dao = new Mock<IVenueDAO>(MockBehavior.Strict);
        var existing = Existing(current, 0, "hidden note");
        existing.Venues[0].VenueName = "Name";
        existing.Venues[0].VenueAddr = "Address";
        dao.Setup(x => x.GetById(7)).Returns(existing);
        dao.Setup(x => x.ChangeStatus(7, target, "admin")).Returns(new VenueResult { ResponseCode = 1, ResponseMessage = "changed" });
        var result = new VenueService(dao.Object).Save(new() { VenueID = 7, VenueName = "Name", VenueAddr = "Address", Status = target, UpdatedBy = "admin" });
        Assert.Equal(1, result.ResponseCode);
        Assert.Equal("changed", result.Description);
        dao.Verify(x => x.Save(It.IsAny<VenueSaveData>()), Times.Never());
        dao.VerifyAll();
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(-3, 1)]
    [InlineData(1, -5)]
    public void CombinedEditOrdersMutationsAndReportsPartialSuccess(int saveCode, int statusCode)
    {
        var dao = new Mock<IVenueDAO>(MockBehavior.Strict);
        var sequence = new MockSequence();
        dao.InSequence(sequence).Setup(x => x.GetById(7)).Returns(Existing("ACTIVE", 0, "preserve note"));
        dao.InSequence(sequence).Setup(x => x.Save(It.Is<VenueSaveData>(r => r.VenueID == 7 && r.Status == "ACTIVE" && r.Note == "preserve note" && r.VenueName == "Changed" && r.VenueAddr == "Address")))
            .Returns(new VenueResult { ResponseCode = saveCode, ResponseMessage = "save outcome", NewVenueID = 7 });
        if (saveCode == 1)
        {
            dao.InSequence(sequence).Setup(x => x.ChangeStatus(7, "INACTIVE", "admin"))
                .Returns(new VenueResult { ResponseCode = statusCode, ResponseMessage = "status business message" });
        }
        var result = new VenueService(dao.Object).Save(new() { VenueID = 7, VenueName = "Changed", VenueAddr = "Address", Status = "INACTIVE", UpdatedBy = "admin" });
        Assert.Equal(saveCode == 1 ? statusCode : saveCode, result.ResponseCode);
        if (saveCode != 1)
        {
            Assert.Equal("save outcome", result.Description);
            dao.Verify(x => x.ChangeStatus(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string?>()), Times.Never());
        }
        else if (statusCode != 1)
        {
            Assert.Equal("Thông tin địa điểm đã được cập nhật nhưng thay đổi trạng thái thất bại: status business message", result.Description);
            Assert.Equal("VENUE_METADATA_SAVED", result.Extend);
            Assert.False(result.Status);
        }
        else
        {
            Assert.Equal("status business message", result.Description);
        }
        dao.VerifyAll();
        dao.Verify(x => x.GetById(7), Times.Once());
    }

    [Fact]
    public void StatusOnlyFailurePreservesBusinessMessageWithoutPartialMarker()
    {
        var dao = new Mock<IVenueDAO>(MockBehavior.Strict);
        var existing = Existing("ACTIVE", 0);
        existing.Venues[0].VenueName = "Name"; existing.Venues[0].VenueAddr = "Address";
        dao.Setup(x => x.GetById(7)).Returns(existing);
        dao.Setup(x => x.ChangeStatus(7, "INACTIVE", null)).Returns(new VenueResult { ResponseCode = -5, ResponseMessage = "guard" });
        var result = new VenueService(dao.Object).Save(new() { VenueID = 7, VenueName = "Name", VenueAddr = "Address", Status = "INACTIVE" });
        Assert.Equal(-5, result.ResponseCode); Assert.Equal("guard", result.Description);
        Assert.NotEqual("VENUE_METADATA_SAVED", result.Extend);
        dao.Verify(x => x.Save(It.IsAny<VenueSaveData>()), Times.Never());
    }

    [Theory]
    [InlineData("INVALID")]
    [InlineData("active")]
    [InlineData("")]
    public void InvalidStatusIsRejectedBeforeReadOrMutation(string status)
    {
        var dao = new Mock<IVenueDAO>(MockBehavior.Strict);
        var result = new VenueService(dao.Object).Save(new() { VenueID = 7, VenueName = "Name", VenueAddr = "Address", Status = status });
        Assert.True(result.ResponseCode < 0);
        dao.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("ACTIVE")]
    [InlineData("PAUSED")]
    [InlineData("INACTIVE")]
    public void CreateAcceptsAllApprovedStatusesAndPreservesSpFailure(string status)
    {
        var dao = new Mock<IVenueDAO>(MockBehavior.Strict);
        dao.Setup(x => x.Save(It.Is<VenueSaveData>(r => r.VenueID == 0 && r.Status == status && r.Note == null)))
            .Returns(new VenueResult { ResponseCode = -3, ResponseMessage = "duplicate venue" });
        var result = new VenueService(dao.Object).Save(new() { VenueName = "Name", VenueAddr = "Address", Status = status });
        Assert.Equal(-3, result.ResponseCode); Assert.Equal("duplicate venue", result.Description);
        dao.VerifyAll();
    }

    [Fact]
    public void FailedDetailPreventsBothMutations()
    {
        var dao = new Mock<IVenueDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetById(7)).Returns(new VenueResult { ResponseCode = -4, ResponseMessage = "missing" });
        var service = new VenueService(dao.Object);
        var edit = service.Save(new() { VenueID = 7, VenueName = "Name", VenueAddr = "Address", Status = "ACTIVE" });
        var delete = service.Delete(new() { VenueID = 7 });
        Assert.Equal(-4, edit.ResponseCode); Assert.Equal("missing", edit.Description);
        Assert.Equal(-4, delete.ResponseCode); Assert.Equal("missing", delete.Description);
        dao.Verify(x => x.Save(It.IsAny<VenueSaveData>()), Times.Never());
        dao.Verify(x => x.Delete(It.IsAny<int>(), It.IsAny<string?>()), Times.Never());
    }

    [Fact]
    public void InvalidInputsDoNotReachPersistence()
    {
        var service = new VenueService(new Mock<IVenueDAO>(MockBehavior.Strict).Object);
        Assert.True(service.Save(new() { VenueName = " ", VenueAddr = "Address" }).ResponseCode < 0);
        Assert.True(service.Save(new() { VenueName = "Name", VenueAddr = new string('x', 301) }).ResponseCode < 0);
        Assert.True(service.Delete(new() { VenueID = 0 }).ResponseCode < 0);
        Assert.True(service.GetList(new() { PageIndex = 0 }).ResponseCode < 0);
        Assert.True(service.GetList(new() { FromDate = new DateTime(2026, 9, 2), ToDate = new DateTime(2026, 9, 1) }).ResponseCode < 0);
    }
}
