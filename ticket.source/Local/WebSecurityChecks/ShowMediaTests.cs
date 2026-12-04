using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Configuration;
using Moq;
using WEB.Ticket.Controllers;
using WEB.Ticket.Models;
using Xunit;

namespace WebSecurityChecks;

public class ShowMediaTests
{
    [Fact]
    public async Task Gallery_preserves_order_filters_unsafe_urls_and_deduplicates()
    {
        var client = new Mock<IHomePageClient>();
        client.Setup(x => x.GetShowDetail(It.IsAny<ClientRequest.CircusAPIs.HomePageGetShowDetail>()))
            .ReturnsAsync(new DataResponsive<ClientResponse.CircusAPIs.HomePageShowDetailModel>().returnData(new()
            {
                ShowID = 7, ShowName = "Synthetic", Description = "",
                GalleryData = ["/images/a.png", "javascript:alert(1)", "/images/a.png", "//outside.invalid/a.png", "https://media.invalid/b.png", "", "https://user:secret@media.invalid/c.png"],
                TrailerUrl = "javascript:alert(1)"
            }, EResponseCode.SUCCESS));
        var url = new Mock<IUrlHelper>();
        url.Setup(x => x.RouteUrl(It.IsAny<UrlRouteContext>())).Returns("/san-pham-nghe-thuat/synthetic-7");
        url.Setup(x => x.IsLocalUrl(It.IsAny<string>())).Returns((string value) => value.StartsWith('/') && !value.StartsWith("//"));
        url.Setup(x => x.Content(It.IsAny<string>())).Returns((string value) => value);
        var controller = new ShowController(client.Object, new ConfigurationBuilder().Build())
        { Url = url.Object, ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        var view = Assert.IsType<ViewResult>(await controller.Details("synthetic", 7));
        var model = Assert.IsType<ShowDetailViewModel>(view.Model);
        Assert.Equal(new[] { "/images/a.png", "https://media.invalid/b.png" }, model.GalleryImages);
        Assert.Null(model.TrailerUrl);
    }
}
