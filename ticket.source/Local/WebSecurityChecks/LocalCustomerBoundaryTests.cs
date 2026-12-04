using APIs.HomePage.Controllers;
using APIs.HomePage.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Model.HomePage;
using Moq;
using Xunit;

namespace WebSecurityChecks;

public class LocalCustomerBoundaryTests
{
    [Theory]
    [InlineData(null, "Development")]
    [InlineData("false", "Development")]
    [InlineData("true", "Production")]
    public async Task New_login_is_unavailable_outside_local_development(string? flag, string environmentName)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = flag }).Build();
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.EnvironmentName).Returns(environmentName);
        var controller = new LocalCustomerController(config, environment.Object);

        Assert.IsType<NotFoundResult>(await controller.Login(new LocalCustomerLoginRequest(), CancellationToken.None));
    }

    [Fact]
    public async Task Parallel_guesses_cannot_bypass_the_five_attempt_budget()
    {
        var limiter = new LocalCustomerLoginLimiter();
        var attempts = await Task.WhenAll(Enumerable.Range(0, 100).Select(_ => Task.Run(() => limiter.TryEnter("loopback|synthetic"))));
        Assert.Equal(5, attempts.Count(allowed => allowed));
        Assert.True(limiter.TryEnter("loopback|other-synthetic"));
        limiter.Succeeded("loopback|synthetic");
        Assert.True(limiter.TryEnter("loopback|synthetic"));
    }
}
