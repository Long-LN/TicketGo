using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.Admin.Models;
using Lib.Utils;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;
using Request = APIClient.Ticket.Admin.Models.ClientRequest.TicketAPIsAdmin;
using HallRequest = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin;
using HallResponse = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace Security.Tests;

public class CmsListPagingTests
{
    [Theory]
    [InlineData(null, 10)]
    [InlineData(10, 10)]
    [InlineData(20, 20)]
    public async Task VenueDefaultAndExplicitSizeReachClientAndView(int? selectedSize, int expectedSize)
    {
        var request = new VenueListRequest { PageIndex = 2, Keyword = "venue", Status = "ACTIVE", FromDate = new(2026, 10, 1) };
        if (selectedSize.HasValue)
        {
            request.PageSize = selectedSize.Value;
        }
        var client = new Mock<IVenueClient>(MockBehavior.Strict);
        client.Setup(x => x.GetList(It.Is<VenueListRequest>(r => r.PageIndex == 2 && r.PageSize == expectedSize
            && r.Keyword == "venue" && r.Status == "ACTIVE" && r.FromDate == request.FromDate)))
            .ReturnsAsync(new DataResponsive<VenueListResponse> { ResponseCode = 1, Data = new() { TotalRecords = 21 } });
        var controller = new CMS.Controllers.VenueController(client.Object);
        var view = Assert.IsType<PartialViewResult>(await controller.GetList(request));
        Assert.Equal(2, controller.ViewData["PageIndex"]);
        Assert.Equal(expectedSize, controller.ViewData["PageSize"]);
        Assert.Equal(21, Assert.IsType<DataResponsive<VenueListResponse>>(view.Model).Data.TotalRecords);
        client.VerifyAll();
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(10, 10)]
    [InlineData(20, 20)]
    public async Task HallFallbackAndExplicitSizeReachClientAndView(int selectedSize, int expectedSize)
    {
        var from = new DateTime(2026, 10, 1);
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        client.Setup(x => x.HallManage_GetListResponse(It.Is<HallRequest.HallManageGetList>(r => r.PageIndex == 2
            && r.PageSize == expectedSize && r.Keyword == "hall" && r.Status == "UNUSED" && r.VenueId == 7 && r.FromDate == from)))
            .ReturnsAsync(new DataResponsive<HallResponse.HallManageGetList> { ResponseCode = 1, Data = new() { TotalRecords = 21 } });
        var controller = new CMS.Controllers.SystemManageController(null!, client.Object, null!, null!);
        var view = Assert.IsType<PartialViewResult>(await controller.HallManage_Partial("hall", "UNUSED", 2, selectedSize, 7, from));
        Assert.Equal(2, controller.ViewData["PageIndex"]);
        Assert.Equal(expectedSize, controller.ViewData["PageSize"]);
        Assert.Equal(21, Assert.IsType<HallResponse.HallManageGetList>(view.Model).TotalRecords);
        client.VerifyAll();
    }

    [Theory]
    [InlineData(null, 10)]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(10, 10)]
    [InlineData(20, 20)]
    public async Task ShowDefaultAndExplicitSizeReachClientAndView(int? selectedSize, int expectedSize)
    {
        var request = new Request.ShowGetList { PageIndex = 2, Keyword = "show", Status = "DRAFT", CategoryId = 1, FromDate = new(2026, 10, 1) };
        if (selectedSize.HasValue)
        {
            request.PageSize = selectedSize.Value;
        }
        var client = new Mock<IShowClient>(MockBehavior.Strict);
        client.Setup(x => x.GetListShowResult(It.Is<Request.ShowGetList>(r => r.PageIndex == 2 && r.PageSize == expectedSize
            && r.Keyword == "show" && r.Status == "DRAFT" && r.CategoryId == 1 && r.FromDate == request.FromDate)))
            .ReturnsAsync(new DataResponsive<Response.ShowGetList> { ResponseCode = 1, Data = new() { TotalRecords = 21 } });
        var controller = new CMS.Controllers.ShowController(client.Object, null!, null!);
        var view = Assert.IsType<PartialViewResult>(await controller.ShowGetList(request));
        Assert.Equal(2, controller.ViewData["PageIndex"]);
        Assert.Equal(expectedSize, controller.ViewData["PageSize"]);
        Assert.Equal(21, Assert.IsType<Response.ShowGetList>(view.Model).TotalRecords);
        client.VerifyAll();
    }
}
