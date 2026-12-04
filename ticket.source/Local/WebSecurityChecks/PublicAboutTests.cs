using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using DataAccess.Ticket.DAO;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Service.HomePage.Service;
using WEB.Ticket.Models;
using Xunit;

namespace WebSecurityChecks;

[Collection("Static configuration")]
public sealed class PublicAboutTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    public async Task Nonlocal_provider_does_not_read_new_projection(string? flag)
    {
        var previous = Config.configuration;
        try
        {
            Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Ticket:Local:Enabled"] = flag }).Build();
            var result = await new HomePageService(new Mock<IHomePageDAO>(MockBehavior.Strict).Object,Mock.Of<ITicketDAO>()).GetAbout();
            Assert.False(result.Status);
            Assert.Null(result.Data);
        }
        finally { Config.configuration = previous; }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task About_error_is_independent_of_other_sections_and_success_is_sanitized(bool succeeds)
    {
        var previous = Config.configuration;
        try
        {
            Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Ticket:Local:Enabled"] = "true" }).Build();
            var client = new Mock<IHomePageClient>();
            client.Setup(x => x.GetBusinessSectors()).ReturnsAsync(new DataResponsive<List<ClientResponse.CircusAPIs.HomePageBusinessSectorModel>>().returnData([],EResponseCode.SUCCESS));
            client.Setup(x => x.GetStaffs()).ThrowsAsync(new InvalidOperationException("private fixture"));
            client.Setup(x => x.GetSiteCapabilities()).ReturnsAsync(new DataResponsive<List<ClientResponse.CircusAPIs.HomePageSiteCapabilityModel>>().returnData([],EResponseCode.SUCCESS));
            if (succeeds)
            {
                client.Setup(x => x.GetAbout(It.IsAny<CancellationToken>())).ReturnsAsync(new DataResponsive<ClientResponse.CircusAPIs.HomePageAbout>().returnData(new() { ContentHTML = "<p>Tiếng Việt <strong>About</strong></p><script>alert(1)</script><a href='javascript:alert(2)'>link</a>" },EResponseCode.SUCCESS));
            }
            else
            {
                client.Setup(x => x.GetAbout(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("private fixture"));
            }
            var controller = new WEB.Ticket.Controllers.HomeController(Mock.Of<IUserClient>(),client.Object)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }, Url = Mock.Of<IUrlHelper>()
            };
            var result = Assert.IsType<ViewResult>(await controller.About());
            var model = Assert.IsType<AboutViewModel>(result.Model);
            Assert.Equal(succeeds, model.ContentAvailable);
            Assert.True(model.SectorsAvailable);
            Assert.True(model.CapabilitiesAvailable);
            Assert.False(model.StaffsAvailable);
            Assert.DoesNotContain("script",model.ContentHtml);
            Assert.DoesNotContain("javascript:",model.ContentHtml);
            if (succeeds) Assert.Contains("Tiếng Việt <strong>About</strong>",model.ContentHtml);
        }
        finally { Config.configuration = previous; }
    }
}
