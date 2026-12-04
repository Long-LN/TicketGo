using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Moq;
using Service.HomePage.Service;
using Xunit;

namespace WebSecurityChecks;

public class ShowScheduleReadTests
{
    [Theory]
    [InlineData("OPEN_SALE", true, true)]
    [InlineData("READY", false, true)]
    [InlineData("SOLD_OUT", false, true)]
    [InlineData("CLOSE_SALE", false, true)]
    [InlineData("PAUSED", false, false)]
    [InlineData("RUNNING", false, false)]
    [InlineData("ENDED", false, false)]
    [InlineData("CANCELED", false, false)]
    [InlineData("UNKNOWN", false, false)]
    [InlineData("open_sale", true, true)]
    public async Task Detail_preserves_stored_schedule_state_and_booking_permission(string status, bool canBook, bool selected)
    {
        var schedules = new List<ShowScheduleDropdownResponse> { Schedule(10, status, DateTime.Now.AddDays(1)) };
        var service = CreateService(schedules);

        var result = await service.GetShowDetail(new Model.HomePage.HomePageGetShowDetailRequestData { ShowID = 7 });

        Assert.Equal(1, result.ResponseCode);
        Assert.Equal(canBook, result.Data.CanBook);
        Assert.Equal(selected ? 10 : (int?)null, result.Data.DisplayScheduleId);
    }

    [Theory]
    [InlineData("past")]
    [InlineData("empty")]
    [InlineData("wrong-show")]
    [InlineData("invalid-id")]
    [InlineData("dependency")]
    public async Task Missing_or_invalid_schedule_source_never_grants_booking(string scenario)
    {
        var schedule = Schedule(10, "OPEN_SALE", DateTime.Now.AddDays(1));
        if (scenario == "past") schedule.StartTime = DateTime.Now.AddDays(-1);
        if (scenario == "wrong-show") schedule.ShowID = 999;
        if (scenario == "invalid-id") schedule.ScheduleId = 0;
        var service = CreateService(scenario == "empty" ? [] : [schedule], scenario == "dependency");

        var result = await service.GetShowDetail(new Model.HomePage.HomePageGetShowDetailRequestData { ShowID = 7 });

        Assert.Equal(1, result.ResponseCode);
        Assert.False(result.Data.CanBook);
        Assert.Null(result.Data.DisplayScheduleId);
    }

    [Fact]
    public async Task Open_sale_has_priority_then_nearest_time_and_schedule_id()
    {
        var next = DateTime.Now.AddDays(1);
        var service = CreateService([Schedule(1, "READY", next), Schedule(40, "OPEN_SALE", next.AddDays(2)),
            Schedule(30, "OPEN_SALE", next.AddDays(1)), Schedule(20, "OPEN_SALE", next.AddDays(1))]);

        var result = await service.GetShowDetail(new Model.HomePage.HomePageGetShowDetailRequestData { ShowID = 7 });

        Assert.True(result.Data.CanBook);
        Assert.Equal(20, result.Data.DisplayScheduleId);
    }

    private static ShowScheduleDropdownResponse Schedule(int id, string status, DateTime start) => new()
    {
        ScheduleId = id, ShowID = 7, Status = status, StartTime = start, EndTime = start.AddHours(1)
    };

    private static HomePageService CreateService(List<ShowScheduleDropdownResponse> schedules, bool failed = false)
    {
        var dao = new Mock<IHomePageDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowDetailAsync(It.IsAny<HomePageGetShowDetailRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HomePageShowDetailDto { ResponseCode = 1, ShowID = 7, ShowName = "Synthetic show" });
        dao.Setup(x => x.GetShowSchedulesAsync(7, It.IsAny<CancellationToken>()))
            .Returns(failed ? Task.FromException<HomePageScheduleListDto>(new HttpRequestException("Synthetic schedule dependency failure"))
                : Task.FromResult(new HomePageScheduleListDto { ResponseCode = 1, Schedules = schedules }));
        return new HomePageService(dao.Object, new Mock<ITicketDAO>(MockBehavior.Strict).Object);
    }
}
