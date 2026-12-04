using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using WEB.Ticket.Controllers;
using Xunit;

namespace WebSecurityChecks;

public class ShowInputTests
{
    [Theory]
    [InlineData("not-a-date", null)]
    [InlineData(null, "2026-02-30")]
    [InlineData("2026-11-07", "2026-11-05")]
    public async Task Invalid_local_date_filters_are_rejected_before_client(string? from, string? to)
    {
        var client = new Mock<IHomePageClient>(MockBehavior.Strict);
        using var services = CreateServices(client);
        var controller = ActivatorUtilities.CreateInstance<ShowController>(services);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } };

        Assert.IsType<BadRequestObjectResult>(await controller.Index(from: from, to: to));

        client.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(13)]
    public async Task Invalid_local_calendar_payload_is_rejected_before_client(int? month)
    {
        var client = new Mock<IHomePageClient>(MockBehavior.Strict);
        using var services = CreateServices(client);
        var controller = ActivatorUtilities.CreateInstance<ShowController>(services);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } };
        var request = month.HasValue ? new ClientRequest.CircusAPIs.HomePageGetScheduleCalendar { Year = 2026, Month = month.Value } : null;

        Assert.IsType<BadRequestObjectResult>(await controller.GetScheduleCalendar(request!));

        client.VerifyNoOtherCalls();
    }

    private static ServiceProvider CreateServices(Mock<IHomePageClient> client)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = "true" }).Build();
        return new ServiceCollection().AddSingleton<IConfiguration>(configuration).AddSingleton(client.Object).BuildServiceProvider();
    }
}
