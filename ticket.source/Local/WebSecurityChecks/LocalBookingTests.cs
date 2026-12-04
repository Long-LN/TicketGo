using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;
using Service.HomePage.Service;
using Xunit;

namespace WebSecurityChecks;

public sealed class LocalBookingTests
{
    [Fact]
    public async Task Schedule_picker_uses_the_existing_row_DAO_and_filters_other_shows_and_closed_history()
    {
        var schedules = new Mock<IHomePageDAO>(MockBehavior.Strict);
        schedules.Setup(x => x.GetShowSchedulesAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(new HomePageScheduleListDto
        {
            ResponseCode = 1,
            Schedules = [
                new ShowScheduleDropdownResponse { ScheduleId = 4, ShowID = 7, ShowName = "local", StartTime = DateTime.Now.AddDays(1), EndTime = DateTime.Now.AddDays(1).AddHours(1), Status = "OPEN_SALE" },
                new ShowScheduleDropdownResponse { ScheduleId = 5, ShowID = 8, StartTime = DateTime.Now, EndTime = DateTime.Now.AddHours(1), Status = "OPEN_SALE" },
                new ShowScheduleDropdownResponse { ScheduleId = 6, ShowID = 7, StartTime = DateTime.Now.AddDays(-1), EndTime = DateTime.Now.AddHours(-1), Status = "ENDED" }
            ]
        });
        var result = await new LocalBookingService(Mock.Of<ILocalBookingDAO>(), schedules.Object).GetSchedulesAsync(7, CancellationToken.None);
        Assert.True(result.Status);
        Assert.Equal(4, Assert.Single(result.Data).ScheduleId);
    }
    [Fact]
    public async Task Configured_customer_limit_is_decided_by_DB_without_an_unreviewed_128_seat_cap()
    {
        var dao = new Mock<ILocalBookingDAO>(MockBehavior.Strict);
        var session = Guid.NewGuid().ToString();
        var request = Guid.NewGuid();
        var seats = Enumerable.Range(1, 220).ToArray();
        dao.Setup(x => x.ExecuteAsync(LocalBookingOperation.Selection, 7, session, 1, seats, Guid.Empty, request, 0, It.IsAny<CancellationToken>()))
            .ReturnsAsync((400, -600, "Ticket limit exceeded", (string?)null));
        var result = await new LocalBookingService(dao.Object, Mock.Of<IHomePageDAO>()).ExecuteAsync(LocalBookingOperation.Selection, 7, session, 1, seats, Guid.Empty, request, 0, CancellationToken.None);
        Assert.Equal("Ticket limit exceeded", result.Result.Description);
        dao.VerifyAll();
    }
    [Fact]
    public async Task Auth_dependency_failure_on_public_snapshot_remains_503_instead_of_invalid_credentials()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ticket:Local:Enabled"] = "true", ["Ticket:Local:SeatHoldsEnabled"] = "true"
        }).Build();
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.EnvironmentName).Returns("Development");
        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = "Bearer synthetic";
        context.Items["LocalCustomerSessionUnavailable"] = true;
        var api = new APIs.HomePage.Controllers.LocalBookingController(config, environment.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
        var response = Assert.IsType<ObjectResult>(await api.Snapshot(1, CancellationToken.None));
        Assert.Equal(503, response.StatusCode);
    }
    [Fact]
    public async Task Revoked_cookie_write_returns_401_before_reusing_a_principal_bound_CSRF_token()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ticket:Local:Enabled"] = "true", ["Ticket:Local:SeatHoldsEnabled"] = "true"
        }).Build();
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.EnvironmentName).Returns("Development");
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        var web = new WEB.Ticket.Controllers.LocalBookingController(config, environment.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
        var response = Assert.IsType<UnauthorizedObjectResult>(await web.Selection(new Model.HomePage.LocalBookingSelectionRequest(), CancellationToken.None));
        Assert.Equal(401, response.StatusCode);
    }
    [Theory]
    [InlineData(null, "Development", "true")]
    [InlineData("false", "Development", "true")]
    [InlineData("true", "Production", "true")]
    [InlineData("true", "Development", null)]
    [InlineData("true", "Development", "false")]
    public async Task Booking_remains_unavailable_without_explicit_local_development_flag(string? local, string environmentName, string? booking)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ticket:Local:Enabled"] = local, ["Ticket:Local:SeatHoldsEnabled"] = booking
        }).Build();
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.EnvironmentName).Returns(environmentName);
        var api = new APIs.HomePage.Controllers.LocalBookingController(config, environment.Object);
        var web = new WEB.Ticket.Controllers.LocalBookingController(config, environment.Object);
        Assert.IsType<NotFoundResult>(await api.Snapshot(1, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await web.Snapshot(1, CancellationToken.None));
    }

    [Theory]
    [InlineData(401, -8102)]
    [InlineData(404, -404)]
    [InlineData(409, -1)]
    [InlineData(400, -600)]
    public async Task Rejected_DB_operation_preserves_error_and_strips_any_accidental_snapshot(int status, int code)
    {
        var dao = new Mock<ILocalBookingDAO>(MockBehavior.Strict);
        var session = Guid.NewGuid().ToString();
        var request = Guid.NewGuid();
        dao.Setup(x => x.ExecuteAsync(LocalBookingOperation.Selection, 7, session, 1, It.IsAny<int[]>(), Guid.Empty, request, 2, It.IsAny<CancellationToken>()))
            .ReturnsAsync((status, code, "Synthetic rejection", "{\"HoldId\":\"untrusted\"}"));
        var response = await new LocalBookingService(dao.Object, Mock.Of<IHomePageDAO>()).ExecuteAsync(LocalBookingOperation.Selection, 7, session, 1, [4], Guid.Empty, request, 2, CancellationToken.None);
        Assert.Equal(status, response.HttpStatus);
        Assert.Equal(code, response.Result.ResponseCode);
        Assert.False(response.Result.Status);
        Assert.Null(response.Result.Data);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DB_exception_or_malformed_success_fails_closed_without_payload(bool databaseError)
    {
        var dao = new Mock<ILocalBookingDAO>(MockBehavior.Strict);
        var setup = dao.Setup(x => x.ExecuteAsync(LocalBookingOperation.Snapshot, 0, "", 1, null, Guid.Empty, Guid.Empty, 0, It.IsAny<CancellationToken>()));
        if (databaseError)
        {
            setup.ThrowsAsync(new InvalidOperationException("Synthetic private payload"));
        }
        else
        {
            setup.ReturnsAsync((200, 1, "Success", "invalid-json"));
        }
        var response = await new LocalBookingService(dao.Object, Mock.Of<IHomePageDAO>()).ExecuteAsync(LocalBookingOperation.Snapshot, 0, "", 1, null, Guid.Empty, Guid.Empty, 0, CancellationToken.None);
        Assert.Equal(503, response.HttpStatus);
        Assert.Equal(EResponseCode.EXCEPTION.Id, response.Result.ResponseCode);
        Assert.Null(response.Result.Data);
        Assert.DoesNotContain("Synthetic private", response.Result.Description);
    }
}
