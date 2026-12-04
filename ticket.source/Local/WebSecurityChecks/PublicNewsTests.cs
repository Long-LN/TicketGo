using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using WEB.Ticket.Controllers;
using WEB.Ticket.Models;
using Xunit;

namespace WebSecurityChecks;

public sealed class PublicNewsTests
{
    [Fact]
    public async Task Category_filter_excludes_other_category_and_is_retained_for_navigation()
    {
        var rows = new List<ClientResponse.CircusAPIs.HomePageNewsModel>
        {
            new() { ArticleID = 1, CategoryID = 3, Title = "Selected category" },
            new() { ArticleID = 2, CategoryID = 4, Title = "Other category" }
        };
        var client = new Mock<IHomePageClient>();
        client.Setup(x => x.GetNewsList(It.IsAny<ClientRequest.CircusAPIs.HomePageGetNewsList>()))
            .ReturnsAsync((ClientRequest.CircusAPIs.HomePageGetNewsList request) => new DataResponsive<PagingResponse<ClientResponse.CircusAPIs.HomePageNewsModel>>().returnData(new()
            {
                Items = rows.Where(row => !request.CategoryID.HasValue || row.CategoryID == request.CategoryID).ToList(),
                PageIndex = request.PageIndex, PageSize = request.PageSize, TotalRecords = 11
            },EResponseCode.SUCCESS));
        client.Setup(x => x.GetMostViewedNews(It.IsAny<ClientRequest.CircusAPIs.HomePageGetMostViewedNews>())).ReturnsAsync(new DataResponsive<List<ClientResponse.CircusAPIs.HomePageNewsModel>>().returnData([],EResponseCode.SUCCESS));
        client.Setup(x => x.GetNewsSubTagList()).ReturnsAsync(new DataResponsive<List<string>>().returnData([],EResponseCode.SUCCESS));
        var url = new Mock<IUrlHelper>();
        url.Setup(x => x.Content(It.IsAny<string>())).Returns((string path) => path);
        var controller = new NewsController(client.Object) { Url = url.Object, ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        var result = Assert.IsType<ViewResult>(await controller.Index(category:3));
        var model = Assert.IsType<NewsIndexViewModel>(result.Model);
        Assert.Equal("Selected category",Assert.Single(model.Articles.Items).Title);
        Assert.Equal(3, model.CategoryID);
        Assert.True(model.Articles.HasNextPage);
    }
}
