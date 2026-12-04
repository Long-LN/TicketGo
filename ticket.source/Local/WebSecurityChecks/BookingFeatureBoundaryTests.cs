using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;
using Xunit;

namespace WebSecurityChecks;

public sealed class BookingFeatureBoundaryTests
{
    [Theory]
    [InlineData(null, null, "Development")]
    [InlineData(false, true, "Development")]
    [InlineData(true, false, "Development")]
    [InlineData(true, true, "Production")]
    public async Task New_gate_routes_remain_closed_without_local_development_and_explicit_flag(bool? local, bool? gate, string environment)
    {
        var values = new Dictionary<string, string?>();
        if (local.HasValue) values["Ticket:Local:Enabled"] = local.Value.ToString();
        if (gate.HasValue) values["Ticket:Local:GateEnabled"] = gate.Value.ToString();
        var config = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var host = new Mock<IHostEnvironment>(); host.SetupGet(x => x.EnvironmentName).Returns(environment);
        var api = new APIs.AppCheckIn.Controllers.LocalGateController(config, host.Object)
        { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        Assert.IsType<NotFoundResult>(await api.Login(null, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await api.Schedules(CancellationToken.None));
    }

    [Theory]
    [InlineData(null, null, "Development")]
    [InlineData(false, true, "Development")]
    [InlineData(true, false, "Development")]
    [InlineData(true, true, "Production")]
    public async Task New_order_routes_do_not_resolve_services_or_read_orders_outside_the_local_flag(bool? local, bool? holds, string environment)
    {
        var values = new Dictionary<string, string?>();
        if (local.HasValue) values["Ticket:Local:Enabled"] = local.Value.ToString();
        if (holds.HasValue) values["Ticket:Local:SeatHoldsEnabled"] = holds.Value.ToString();
        var config = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var host = new Mock<IHostEnvironment>(); host.SetupGet(x => x.EnvironmentName).Returns(environment);
        var api = new APIs.HomePage.Controllers.LocalOrdersController(config, host.Object)
        { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        Assert.IsType<NotFoundResult>(await api.Create(null, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await api.List());
        var web = new WEB.Ticket.Controllers.LocalOrdersController(config, host.Object)
        { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        Assert.IsType<NotFoundResult>(web.Index(null));
    }
}
