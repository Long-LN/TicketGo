using APIClient.Ticket.Admin.IAPIClient;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Model.Admin;
using Moq;
using MySqlConnector;
using MySQLHelpers;
using Newtonsoft.Json;
using Service.Admin.Service;
using Xunit;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace Security.Tests;

public class HallReadTests
{
    private static SystemManageDAOImpl CreateDao(Mock<IMySQLHelper> helper)
    {
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Ticket"] = Encrypt.TripleDESEncrypt("Legacy@Ticket", "test-only")
        }).Build();
        var factory = new Mock<IMySQLHelperFactory>(MockBehavior.Strict);
        factory.Setup(x => x.GetOrAddDBHelper("Ticket", "test-only")).Returns(helper.Object);
        return new SystemManageDAOImpl(factory.Object);
    }

    [Theory]
    [InlineData(false, false, 0)]
    [InlineData(true, false, 0)]
    [InlineData(false, true, 7)]
    [InlineData(true, true, 7)]
    public async Task ListPreservesOptionalFiltersAndRealFieldsAcrossReadLayers(bool hasFrom, bool hasTo, int venueId)
    {
        DateTime? from = hasFrom ? new DateTime(2026, 9, 1) : null;
        DateTime? to = hasTo ? new DateTime(2026, 9, 30) : null;
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetListSP<HallManage>("CMS_SP_Hall_GetList", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                var values = pars.ToDictionary(p => p.ParameterName, p => p.Value);
                Assert.Equal(10, values.Count);
                Assert.Equal("Hall", values["p_Keyword"]);
                Assert.Equal(venueId, values["p_VenueId"]);
                Assert.Equal("CHUA_SD", values["p_Status"]);
                Assert.Equal((object?)from ?? DBNull.Value, values["p_FromDate"]);
                Assert.Equal((object?)to ?? DBNull.Value, values["p_ToDate"]);
                Assert.Equal(2, values["p_PageIndex"]);
                Assert.Equal(20, values["p_PageSize"]);
                pars.Single(p => p.ParameterName == "p_TotalRecords").Value = 21;
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = 1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "ok";
                return new() { new() { HallId = 12, HallName = "Hall", VenueId = 7, VenueName = "Venue",
                    Capacity = 500, Scale = "500 chỗ", BackgroundImageUrl = "/hall.png", TotalSeats = 450,
                    DisplayStatus = "CHUA_SD", Note = "Note" } };
            });
        var service = new SystemManageService(CreateDao(helper));
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        client.Setup(x => x.HallManage_GetListResponse(It.IsAny<Request.HallManageGetList>()))
            .Returns(async (Request.HallManageGetList request) =>
            {
                var apiRequest = JsonConvert.DeserializeObject<HallManage_GetList_RequestData>(JsonConvert.SerializeObject(request))!;
                var apiResponse = await service.HallManage_GetList(apiRequest);
                Assert.Equal(1, apiResponse.ResponseCode);
                return JsonConvert.DeserializeObject<DataResponsive<Response.HallManageGetList>>(JsonConvert.SerializeObject(apiResponse))!;
            });
        var controller = new CMS.Controllers.SystemManageController(null!, client.Object, null!, null!);
        var result = Assert.IsType<PartialViewResult>(await controller.HallManage_Partial("Hall", "CHUA_SD", 2, 20, venueId, from, to));
        var data = Assert.IsType<Response.HallManageGetList>(result.Model);
        Assert.Equal(21, data.TotalRecords);
        var hall = Assert.Single(data.HallManages);
        Assert.Equal(12, hall.HallId);
        Assert.Equal("Hall", hall.HallName);
        Assert.Equal(7, hall.VenueId);
        Assert.Equal("Venue", hall.VenueName);
        Assert.Equal(500, hall.Capacity);
        Assert.Equal("500 chỗ", hall.Scale);
        Assert.Equal("/hall.png", hall.BackgroundImageUrl);
        Assert.Equal(450, hall.TotalSeats);
        Assert.Equal("CHUA_SD", hall.DisplayStatus);
        Assert.Equal("Note", hall.Note);
        helper.VerifyAll();
        helper.VerifyNoOtherCalls();
        client.VerifyAll();
    }

    [Fact]
    public async Task DetailKeepsSingleResultAndSeatJsonInClientContract()
    {
        var expected = new HallManageDetail { HallId = 12, HallName = "Hall", VenueId = 7, VenueName = "Venue",
            VenueAddr = "Address", Capacity = 500, Scale = "500 chỗ", BackgroundImageUrl = "/hall.png",
            SeatTypeConfigJson = "[{\"HallSeatTypeId\":3}]", SeatTypeCountJson = "[{\"SeatCount\":1}]",
            AllowedActions = "VIEW,EDIT,DELETE", ActiveSchedules = 2, TotalLifetimeSchedules = 5, SeatMapJson = "[{\"SeatId\":9}]", DisplayStatus = "CHUA_SD", Note = "Note" };
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetInstanceSP<HallManageDetail>("CMS_SP_Hall_GetById", It.Is<MySqlParameter[]>(p =>
            p.Length == 3 && (int)p[0].Value == 12 && p[0].ParameterName == "p_HallId")))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                pars[1].Value = 1;
                pars[2].Value = "detail-ok";
                return expected;
            });
        var response = await new SystemManageService(CreateDao(helper)).HallManage_GetById(new() { HallID = 12 });
        Assert.Equal(1, response.ResponseCode);
        var result = JsonConvert.DeserializeObject<Response.HallManageGetByID>(JsonConvert.SerializeObject(response.Data))!.HallManageDetail;
        Assert.Equal(expected.HallId, result.HallId);
        Assert.Equal(expected.HallName, result.HallName);
        Assert.Equal(expected.VenueId, result.VenueId);
        Assert.Equal(expected.VenueName, result.VenueName);
        Assert.Equal(expected.VenueAddr, result.VenueAddr);
        Assert.Equal(expected.Capacity, result.Capacity);
        Assert.Equal(expected.Scale, result.Scale);
        Assert.Equal(expected.BackgroundImageUrl, result.BackgroundImageUrl);
        Assert.Equal(expected.DisplayStatus, result.DisplayStatus);
        Assert.Equal(expected.Note, result.Note);
        Assert.Equal(expected.AllowedActions, result.AllowedActions);
        Assert.Equal(expected.ActiveSchedules, result.ActiveSchedules);
        Assert.Equal(expected.TotalLifetimeSchedules, result.TotalLifetimeSchedules);
        Assert.Equal("detail-ok", response.Description);
        Assert.Equal(expected.SeatTypeConfigJson, result.SeatTypeConfigJson);
        Assert.Equal(expected.SeatTypeCountJson, result.SeatTypeCountJson);
        Assert.Equal(expected.SeatMapJson, result.SeatMapJson);
        helper.VerifyAll();
        helper.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ReversedDatesStopAtCmsAndServiceBeforeAnyRead()
    {
        var from = new DateTime(2026, 9, 30);
        var to = new DateTime(2026, 9, 1);
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        var controller = new CMS.Controllers.SystemManageController(null!, client.Object, null!, null!);
        var result = Assert.IsType<PartialViewResult>(await controller.HallManage_Partial("", "", 1, 20, fromDate: from, toDate: to));
        Assert.Empty(Assert.IsType<Response.HallManageGetList>(result.Model).HallManages);
        Assert.NotNull(controller.ViewData["ErrorMessage"]);
        client.VerifyNoOtherCalls();
        var dao = new Mock<ISystemManageDAO>(MockBehavior.Strict);
        var response = await new SystemManageService(dao.Object).HallManage_GetList(new() { FromDate = from, ToDate = to });
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, response.ResponseCode);
        dao.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MalformedBoundDateDoesNotSilentlyRemoveFilter()
    {
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        var controller = new CMS.Controllers.SystemManageController(null!, client.Object, null!, null!);
        controller.ModelState.AddModelError("fromDate", "Invalid date");
        var result = Assert.IsType<PartialViewResult>(await controller.HallManage_Partial("", "", 1, 20));
        Assert.Empty(Assert.IsType<Response.HallManageGetList>(result.Model).HallManages);
        Assert.NotNull(controller.ViewData["ErrorMessage"]);
        client.VerifyNoOtherCalls();
    }
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    [InlineData(-8899)]
    public async Task EmptyListPreservesDbCodeAndMessageThroughCms(int code)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetListSP<HallManage>("CMS_SP_Hall_GetList", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                pars.Single(p => p.ParameterName == "p_TotalRecords").Value = 0;
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = code;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "list-result";
                return new();
            });
        var service = new SystemManageService(CreateDao(helper));
        var response = await service.HallManage_GetList(new());
        Assert.Equal(code, response.ResponseCode);
        Assert.Equal("list-result", response.Description);
        if (code > 0)
        {
            Assert.Empty(response.Data.HallManages);
        }
        else
        {
            Assert.Null(response.Data);
        }
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        client.Setup(x => x.HallManage_GetListResponse(It.IsAny<Request.HallManageGetList>()))
            .ReturnsAsync(JsonConvert.DeserializeObject<DataResponsive<Response.HallManageGetList>>(JsonConvert.SerializeObject(response))!);
        var controller = new CMS.Controllers.SystemManageController(null!, client.Object, null!, null!);
        var view = Assert.IsType<PartialViewResult>(await controller.HallManage_Partial("", "", 1, 20));
        Assert.Empty(Assert.IsType<Response.HallManageGetList>(view.Model).HallManages);
        Assert.Equal(code > 0 ? null : "list-result", controller.ViewData["ErrorMessage"]);
        helper.VerifyAll();
        helper.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-404)]
    [InlineData(-8899)]
    public async Task DetailRejectionPreservesDbResponseRatherThanEmptySuccess(int code)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetInstanceSP<HallManageDetail>("CMS_SP_Hall_GetById", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                pars[1].Value = code;
                pars[2].Value = "detail-rejected";
                return null!;
            });
        var response = await new SystemManageService(CreateDao(helper)).HallManage_GetById(new() { HallID = 42 });
        Assert.Equal(code, response.ResponseCode);
        Assert.Equal("detail-rejected", response.Description);
        Assert.Null(response.Data);
        helper.VerifyAll();
        helper.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(-7, false)]
    public async Task FlatSeatMapPreservesCategoryIdAndReadResult(int code, bool hasSeat)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetListSP<SeatMapView>("CMS_SP_Hall_GetSeatMap", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                pars[1].Value = code;
                pars[2].Value = "seat-result";
                return hasSeat ? new() { new() { SeatId = 9, HallSeatTypeId = 7 } } : new();
            });
        var response = await new SystemManageService(CreateDao(helper)).Hall_GetSeatMap(new() { HallId = 42 });
        Assert.Equal(code, response.ResponseCode);
        Assert.Equal("seat-result", response.Description);
        var client = JsonConvert.DeserializeObject<DataResponsive<Response.HallGetSeatMap>>(JsonConvert.SerializeObject(response))!;
        Assert.Equal(code, client.ResponseCode);
        Assert.Equal("seat-result", client.Description);
        if (hasSeat)
        {
            Assert.Equal(7, Assert.Single(client.Data.SeatMapViews).HallSeatTypeId);
        }
        else if (code > 0)
        {
            Assert.Empty(client.Data.SeatMapViews);
        }
        else
        {
            Assert.Null(client.Data);
        }
        helper.VerifyAll();
        helper.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(2, "UNUSED", null, true)]
    [InlineData(2, "IN_USE", null, false)]
    [InlineData(2, "CLOSED", null, false)]
    [InlineData(2, "CHUA_SD", null, true)]
    [InlineData(2, "UNUSED", "VIEW", false)]
    [InlineData(2, "UNUSED", "", false)]
    [InlineData(2, "UNUSED", "VIEW, EDIT,DELETE", true)]
    [InlineData(2, "UNUSED", "EDIT", true)]
    [InlineData(3, "UNUSED", "", true)]
    [InlineData(3, "UNUSED", "EDIT", true)]
    [InlineData(3, "UNUSED", "VIEW", true)]
    [InlineData(3, "UNUSED", "VIEW,EDIT", true)]
    [InlineData(3, "UNUSED", " view ", true)]
    [InlineData(3, "IN_USE", null, true)]
    [InlineData(3, "IN_USE", "EDIT", true)]
    [InlineData(3, "CLOSED", "", true)]
    public async Task DetailViewUsesReadAccessWhileEditPreservesActionAndStatusGuards(int mode, string status, string? allowedActions, bool allowed)
    {
        var permissionBytes = System.Text.Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new DataAccess.AdminAPI.DTO.UserFunction { IsRead = true, IsUpdate = true }));
        var session = new Mock<Microsoft.AspNetCore.Http.ISession>();
        session.Setup(x => x.TryGetValue(It.IsAny<string>(), out permissionBytes)).Returns(true);
        CMS.Helpers.AppContext.Configure(new Microsoft.AspNetCore.Http.HttpContextAccessor
        {
            HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext { Session = session.Object }
        });
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        client.Setup(x => x.HallManage_GetByIdResponse(It.IsAny<Request.HallManageGetByID>()))
            .ReturnsAsync(new DataResponsive<Response.HallManageGetByID>().returnData(new()
            {
                HallManageDetail = new() { HallId = 12, DisplayStatus = status, AllowedActions = allowedActions }
            }, 1, "detail-ok"));
        var venueClient = new Mock<IVenueClient>(MockBehavior.Strict);
        if (allowed)
        {
            venueClient.Setup(x => x.GetDropdown()).ReturnsAsync(
                new DataResponsive<List<APIClient.Ticket.Admin.Models.VenueDropdownItem>>().returnData(new(), EResponseCode.SUCCESS));
        }
        var controller = new CMS.Controllers.SystemManageController(null!, client.Object, null!, null!);
        var result = await controller.HallManage_Info(12, mode, venueClient.Object);
        if (allowed)
        {
            Assert.IsType<PartialViewResult>(result);
            Assert.Equal(mode, controller.ViewData["ViewType"]);
        }
        else
        {
            Assert.IsType<BadRequestResult>(result);
        }
        client.VerifyAll();
        client.VerifyNoOtherCalls();
        venueClient.VerifyAll();
        venueClient.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("UNUSED", "", true, false, false, false, false)]
    [InlineData("IN_USE", "", true, false, false, false, false)]
    [InlineData("CLOSED", "", true, false, false, false, false)]
    [InlineData("UNUSED", "EDIT", true, true, false, false, false)]
    [InlineData("UNUSED", "VIEW", true, false, false, false, false)]
    [InlineData("UNUSED", "VIEW,EDIT", true, true, false, false, false)]
    [InlineData("UNUSED", null, true, true, true, false, false)]
    [InlineData("IN_USE", null, true, false, false, true, false)]
    [InlineData("CLOSED", null, true, false, false, false, true)]
    [InlineData("UNUSED", "EDIT,DELETE,CLOSE,OPEN", false, false, false, false, false)]
    public async Task ListViewRemainsVisibleWhileMutationButtonsKeepActionAndPermissionGuards(
        string status, string? allowedActions, bool mutationPermissions,
        bool showEdit, bool showDelete, bool showClose, bool showOpen)
    {
        var permissionBytes = System.Text.Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new DataAccess.AdminAPI.DTO.UserFunction
        {
            IsRead = true, IsUpdate = mutationPermissions, IsDelete = mutationPermissions
        }));
        var session = new Mock<Microsoft.AspNetCore.Http.ISession>();
        session.Setup(x => x.TryGetValue(It.IsAny<string>(), out permissionBytes)).Returns(true);
        var http = new Microsoft.AspNetCore.Http.DefaultHttpContext { Session = session.Object };
        CMS.Helpers.AppContext.Configure(new Microsoft.AspNetCore.Http.HttpContextAccessor { HttpContext = http });
        var item = new Microsoft.AspNetCore.Razor.Hosting.RazorCompiledItemLoader()
            .LoadItems(typeof(CMS.Controllers.SystemManageController).Assembly)
            .Single(x => x.Identifier == "/Views/SystemManage/HallManage_Partial.cshtml");
        var page = (Microsoft.AspNetCore.Mvc.Razor.RazorPage<Response.HallManageGetList>)Activator.CreateInstance(item.Type)!;
        using var writer = new StringWriter();
        var viewData = new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary<Response.HallManageGetList>(
            new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(), new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary())
        {
            Model = new() { TotalRecords = 1, HallManages = new() { new() { HallId = 12, HallName = "Hall", DisplayStatus = status, AllowedActions = allowedActions! } } }
        };
        page.ViewData = viewData;
        page.HtmlEncoder = System.Text.Encodings.Web.HtmlEncoder.Default;
        page.ViewContext = new Microsoft.AspNetCore.Mvc.Rendering.ViewContext { HttpContext = http, Writer = writer, ViewData = viewData };
        await page.ExecuteAsync();
        var html = writer.ToString();
        Assert.Contains("class=\"hall-action hall-action-view\"", html);
        Assert.Equal(showEdit, html.Contains("class=\"hall-action hall-action-edit\""));
        Assert.Equal(showDelete, html.Contains("class=\"hall-action hall-action-delete\""));
        Assert.Equal(showClose, html.Contains("class=\"hall-action hall-action-lock\""));
        Assert.Equal(showOpen, html.Contains("class=\"hall-action hall-action-unlock\""));
    }

}
