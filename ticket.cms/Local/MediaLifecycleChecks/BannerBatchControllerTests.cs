using System.Security.Claims;
using System.Text;
using APIClient.Ticket.Admin.IAPIClient;
using CMS.Controllers;
using CMS.Helpers;
using CMS.Models;
using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Helper;
using Lib.Utils.Utility;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Moq;
using Newtonsoft.Json;
using Xunit;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace MediaLifecycleChecks;

public sealed class BannerBatchControllerTests
{
    private static SystemManageController Controller(Mock<ISystemManageClient> client, UserFunction permission)
    {
        var bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(permission));
        var session = new Mock<ISession>();
        session.Setup(value => value.TryGetValue(SessionsManager.SESSION_PERMISSION, out bytes)).Returns(true);
        var http = new DefaultHttpContext { Session = session.Object };
        http.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("UserData", "{\"UserID\":777,\"Username\":\"banner.fixture\"}") }, "fixture"));
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        return new SystemManageController(Mock.Of<IUsersLogDAO>(), client.Object, Mock.Of<IOptionsMonitor<ImageUrlOptions>>(), new ConfigurationBuilder().Build());
    }

    private static (Mock<ISystemManageClient> Client, Response.BannerCategoryInfo Category, List<Response.BannerGeneralInfo> Rows) State()
    {
        var category = new Response.BannerCategoryInfo { CategoryID = 7, CategoryCode = "HOME", Status = "ACTIVE" };
        var rows = new List<Response.BannerGeneralInfo>
        {
            new() { BannerID = 101, Position = 1, BannerName = "A", BannerType = "IMAGE", ImageUrl = "http://localhost:9100/fixture/Banner/a.png", Status = "ACTIVE" },
            new() { BannerID = 102, Position = 2, BannerName = "Video", BannerType = "VIDEO", VideoUrl = "fixture.mp4", Status = "ACTIVE" },
            new() { BannerID = 103, Position = 3, BannerName = "B", BannerType = "IMAGE", ImageUrl = "http://localhost:9100/fixture/Banner/b.png", Status = "ACTIVE" }
        };
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        client.Setup(value => value.GetListBanner(It.IsAny<Request.BannerGetList>())).ReturnsAsync(new DataResponsive<Response.BannerGetList>().returnData(new Response.BannerGetList { Banners = rows, TotalRecords = rows.Count }, EResponseCode.SUCCESS));
        client.Setup(value => value.GetBannerCategories(It.IsAny<Request.BannerCategoryList>())).ReturnsAsync(new DataResponsive<Response.BannerCategoryList>().returnData(new Response.BannerCategoryList { Categories = new() { category } }, EResponseCode.SUCCESS));
        return (client, category, rows);
    }

    private static BannerBatchSave_Req Input(Response.BannerCategoryInfo category, List<Response.BannerGeneralInfo> rows)
    {
        return new BannerBatchSave_Req
        {
            CategoryCode = "HOME", CategoryStatus = "ACTIVE", ExpectedRevision = BannerRevision.Create(category, rows),
            Banners = rows.Where(row => row.BannerType == "IMAGE").Select(row => new BannerBatchItem_Req
            {
                BannerID = row.BannerID, BannerName = row.BannerName, ImageUrl = row.ImageUrl
            }).ToList()
        };
    }

    [Fact]
    public async Task ReorderRetainsVideoSlotAndCanonicalActor()
    {
        var state = State();
        Request.BannerBatchSave? saved = null;
        var expected = new DataResponsive<Response.BannerBatchSave>().returnData(new Response.BannerBatchSave { SavedCount = 3 }, EResponseCode.SUCCESS);
        state.Client.Setup(value => value.BatchSaveBanners(It.IsAny<Request.BannerBatchSave>())).Callback<Request.BannerBatchSave>(value => saved = value).ReturnsAsync(expected);
        var input = Input(state.Category, state.Rows); input.Banners.Reverse();
        var controller = Controller(state.Client, new UserFunction { IsUpdate = true });
        var result = await controller.Banner_BatchSave(input);
        Assert.Same(expected, result.Value);
        Assert.Equal("banner.fixture", saved!.UpdatedBy);
        Assert.Equal(new[] { 103, 102, 101 }, saved.Banners.Select(row => row.BannerID));
        Assert.Equal("VIDEO", saved.Banners[1].BannerType);
        Assert.Equal("fixture.mp4", saved.Banners[1].VideoUrl);
        Assert.Null(saved.Banners[0].Title);
    }

    [Fact]
    public async Task StaleRevisionNeverInvokesWrite()
    {
        var state = State(); var input = Input(state.Category, state.Rows); input.ExpectedRevision = new string('0', 64);
        var result = await Controller(state.Client, new UserFunction { IsInsert = true, IsUpdate = true, IsDelete = true }).Banner_BatchSave(input);
        Assert.Equal(EResponseCode.DATA_CHANGED.Id, Assert.IsType<DataResponsive>(result.Value).ResponseCode);
        state.Client.Verify(value => value.BatchSaveBanners(It.IsAny<Request.BannerBatchSave>()), Times.Never);
    }

    [Theory]
    [InlineData("insert")]
    [InlineData("delete")]
    [InlineData("update")]
    public async Task EachActualChangeRequiresItsOwnGrant(string operation)
    {
        var state = State(); var input = Input(state.Category, state.Rows);
        if (operation == "insert")
        {
            input.Banners.Add(new BannerBatchItem_Req { BannerName = "New", ImageUrl = "http://localhost:9100/fixture/Banner/new.png" });
        }
        if (operation == "delete")
        {
            input.Banners.RemoveAt(0);
        }
        if (operation == "update")
        {
            input.Banners[0].BannerName = "Edited";
        }
        var permission = new UserFunction { IsInsert = operation != "insert", IsDelete = operation != "delete", IsUpdate = operation != "update" };
        var result = await Controller(state.Client, permission).Banner_BatchSave(input);
        Assert.Equal(EResponseCode.PERMISSION_DENIED.Id, Assert.IsType<DataResponsive>(result.Value).ResponseCode);
        state.Client.Verify(value => value.BatchSaveBanners(It.IsAny<Request.BannerBatchSave>()), Times.Never);
    }

    [Fact]
    public async Task ForeignImageIdentityNeverReachesWrite()
    {
        var state = State(); var input = Input(state.Category, state.Rows); input.Banners[0].BannerID = 555;
        var result = await Controller(state.Client, new UserFunction { IsInsert = true, IsDelete = true, IsUpdate = true }).Banner_BatchSave(input);
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, Assert.IsType<DataResponsive>(result.Value).ResponseCode);
        state.Client.Verify(value => value.BatchSaveBanners(It.IsAny<Request.BannerBatchSave>()), Times.Never);
    }
}
