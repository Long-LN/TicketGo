using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Configuration;
using Moq;
using System.Xml.Linq;
using WEB.Ticket.Controllers;
using Xunit;
using Request = APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs;
using Response = APIClient.TicketAPIs.HomePage.Models.ClientResponse.CircusAPIs;

namespace WebSecurityChecks;

public class SeoTests
{
    [Fact]
    public async Task Sitemap_walks_pages_escapes_XML_and_omits_fixture_and_private_links()
    {
        var client = Client();
        var controller = Controller(client, "true");
        controller.Request.PathBase = "/a&b";
        var result = Assert.IsType<ContentResult>(await controller.Sitemap());
        var xml = XDocument.Parse(result.Content!);
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var links = xml.Descendants(ns + "loc").Select(x => x.Value).ToList();
        Assert.Contains("http://localhost:5613/a&b/", links);
        Assert.Equal(51, links.Count(x => x.Contains("/show/")));
        Assert.DoesNotContain(links, x => x.EndsWith("/ticket") || x.Contains("nhac-kich-lua-tu-dat-1"));
        Assert.Empty(xml.Descendants(ns + "lastmod"));
        client.Verify(x => x.GetShowListActive(It.IsAny<Request.HomePageGetShowListActive>()), Times.Exactly(2));
    }

    [Fact]
    public async Task Failed_page_does_not_publish_a_truncated_sitemap()
    {
        var client = Client();
        client.Setup(x => x.GetShowListActive(It.Is<Request.HomePageGetShowListActive>(r => r.PageIndex == 2)))
            .ReturnsAsync(new DataResponsive<PagingResponse<Response.HomePageShowActiveModel>>().returnData(EResponseCode.EXCEPTION));
        var result = Assert.IsType<ObjectResult>(await Controller(client, "true").Sitemap());
        Assert.Equal(503, result.StatusCode);
    }

    [Theory]
    [InlineData("true", "Disallow: /\n")]
    [InlineData("false", "Sitemap: http://localhost:5613/sitemap.xml")]
    public void Robots_separates_local_fixture_environment_from_public_site(string flag, string expected)
    {
        var result = Assert.IsType<ContentResult>(Controller(Client(), flag).RobotsTxt());
        Assert.Contains(expected, result.Content);
    }

    private static Mock<IHomePageClient> Client()
    {
        var client = new Mock<IHomePageClient>(MockBehavior.Strict);
        client.Setup(x => x.GetShowListActive(It.IsAny<Request.HomePageGetShowListActive>()))
            .ReturnsAsync((Request.HomePageGetShowListActive r) => new DataResponsive<PagingResponse<Response.HomePageShowActiveModel>>().returnData(new()
            {
                PageIndex = r.PageIndex, PageSize = r.PageSize, TotalRecords = 51,
                Items = Enumerable.Range(1, 51).Skip((r.PageIndex - 1) * 50).Take(50).Select(id => new Response.HomePageShowActiveModel { ShowID = id, ShowName = "Synthetic" }).ToList()
            }, EResponseCode.SUCCESS));
        client.Setup(x => x.GetNewsList(It.IsAny<Request.HomePageGetNewsList>()))
            .ReturnsAsync((Request.HomePageGetNewsList r) => new DataResponsive<PagingResponse<Response.HomePageNewsModel>>().returnData(new() { PageIndex = r.PageIndex, PageSize = r.PageSize, TotalRecords = 0 }, EResponseCode.SUCCESS));
        return client;
    }

    private static SeoController Controller(Mock<IHomePageClient> client, string flag)
    {
        var url = new Mock<IUrlHelper>();
        url.Setup(x => x.RouteUrl(It.IsAny<UrlRouteContext>())).Returns((UrlRouteContext r) => "/show/" + r.Values!.GetType().GetProperty("id")!.GetValue(r.Values));
        var controller = new SeoController(client.Object, new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = flag }).Build())
        { Url = url.Object, ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        controller.Request.Scheme = "http"; controller.Request.Host = new HostString("localhost", 5613);
        return controller;
    }
}
