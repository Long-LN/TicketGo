using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;
using WEB.Ticket.Controllers;
using WEB.Ticket.Models;
using Xunit;
using Request = APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs;
using Response = APIClient.TicketAPIs.HomePage.Models.ClientResponse.CircusAPIs;

namespace WebSecurityChecks;

public class ShowListResilienceTests
{
    [Fact]
    public async Task Large_local_list_keeps_all_pages_with_bounded_detail_requests()
    {
        var client = CreateClient(36);
        var active = 0;
        var peak = 0;
        client.Setup(x => x.GetShowDetail(It.IsAny<Request.HomePageGetShowDetail>()))
            .Returns(async (Request.HomePageGetShowDetail request) =>
            {
                var current = Interlocked.Increment(ref active);
                int observed;
                do { observed = Volatile.Read(ref peak); }
                while (current > observed && Interlocked.CompareExchange(ref peak, current, observed) != observed);
                try
                {
                    await Task.Delay(25);
                    return Success(new Response.HomePageShowDetailModel { ShowID = request.ShowID, CanBook = true });
                }
                finally { Interlocked.Decrement(ref active); }
            });
        var controller = CreateController(client, "true");

        var view = Assert.IsType<ViewResult>(await controller.Index());
        var model = Assert.IsType<ShowIndexViewModel>(view.Model);

        Assert.True(model.ShowsAvailable);
        Assert.Equal(Enumerable.Range(1, 36), model.Shows.Items.Select(x => x.ShowID));
        Assert.All(model.Shows.Items, show => Assert.True(show.IsOpenSale));
        Assert.InRange(peak, 1, 4);
        client.Verify(x => x.GetShowListActive(It.IsAny<Request.HomePageGetShowListActive>()), Times.Exactly(3));
        client.Verify(x => x.GetShowDetail(It.IsAny<Request.HomePageGetShowDetail>()), Times.Exactly(36));
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    [InlineData(null, false)]
    public async Task A_detail_exception_does_not_hide_other_local_cards(string? flag, bool local)
    {
        var client = CreateClient(3);
        client.Setup(x => x.GetShowDetail(It.IsAny<Request.HomePageGetShowDetail>()))
            .Returns((Request.HomePageGetShowDetail request) => request.ShowID == 2
                ? Task.FromException<DataResponsive<Response.HomePageShowDetailModel>>(new HttpRequestException("Synthetic detail dependency failure"))
                : Task.FromResult(Success(new Response.HomePageShowDetailModel { ShowID = request.ShowID, CanBook = true })));

        var view = Assert.IsType<ViewResult>(await CreateController(client, flag).Index());
        var model = Assert.IsType<ShowIndexViewModel>(view.Model);

        Assert.Equal(local, model.ShowsAvailable);
        if (local)
        {
            Assert.Equal(new[] { 1, 2, 3 }, model.Shows.Items.Select(x => x.ShowID));
            Assert.True(model.Shows.Items[0].IsOpenSale);
            Assert.False(model.Shows.Items[1].IsOpenSale);
            Assert.Equal("Chưa tải được lịch diễn", model.Shows.Items[1].StatusLabel);
            Assert.True(model.Shows.Items[2].IsOpenSale);
        }
        else
        {
            Assert.Empty(model.Shows.Items);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Empty_success_and_list_dependency_failure_remain_distinct(bool failed)
    {
        var client = CreateClient(0);
        if (failed)
            client.Setup(x => x.GetShowListActive(It.IsAny<Request.HomePageGetShowListActive>()))
                .ReturnsAsync(new DataResponsive<PagingResponse<Response.HomePageShowActiveModel>>().returnData(EResponseCode.EXCEPTION));

        var view = Assert.IsType<ViewResult>(await CreateController(client, "true").Index());
        var model = Assert.IsType<ShowIndexViewModel>(view.Model);

        Assert.Equal(!failed, model.ShowsAvailable);
        Assert.Empty(model.Shows.Items);
        client.Verify(x => x.GetShowDetail(It.IsAny<Request.HomePageGetShowDetail>()), Times.Never);
    }

    private static Mock<IHomePageClient> CreateClient(int count)
    {
        var client = new Mock<IHomePageClient>(MockBehavior.Strict);
        client.Setup(x => x.GetShowCategoryList()).ReturnsAsync(Success(new List<Response.HomePageShowCategoryModel>()));
        client.Setup(x => x.GetLocationDropdown()).ReturnsAsync(Success(new List<Response.HomePageLocationDropdownModel>()));
        client.Setup(x => x.GetVenueDropdown(It.IsAny<Request.HomePageGetVenueDropdown>())).ReturnsAsync(Success(new List<Response.HomePageVenueDropdownModel>()));
        client.Setup(x => x.GetShowListActive(It.IsAny<Request.HomePageGetShowListActive>()))
            .ReturnsAsync((Request.HomePageGetShowListActive request) => Success(new PagingResponse<Response.HomePageShowActiveModel>
            {
                PageIndex = request.PageIndex, PageSize = request.PageSize, TotalRecords = count,
                Items = Enumerable.Range(1, count).Skip((request.PageIndex - 1) * request.PageSize).Take(request.PageSize)
                    .Select(id => new Response.HomePageShowActiveModel { ShowID = id, ShowName = "Synthetic show " + id }).ToList()
            }));
        return client;
    }

    private static ShowController CreateController(Mock<IHomePageClient> client, string? flag)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = flag }).Build();
        return new ShowController(client.Object, configuration)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
            Url = new Mock<IUrlHelper>().Object
        };
    }

    private static DataResponsive<T> Success<T>(T data) => new DataResponsive<T>().returnData(data, EResponseCode.SUCCESS);
}
