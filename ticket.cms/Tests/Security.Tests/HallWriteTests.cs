using System.Security.Claims;
using APIClient.Ticket.Admin.IAPIClient;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Http;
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

public class HallWriteTests
{
    private static SystemManageService CreateService(Mock<IMySQLHelper> helper)
    {
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Ticket"] = Encrypt.TripleDESEncrypt("Legacy@Ticket", "test-only")
        }).Build();
        var factory = new Mock<IMySQLHelperFactory>(MockBehavior.Strict);
        factory.Setup(x => x.GetOrAddDBHelper("Ticket", "test-only")).Returns(helper.Object);
        return new SystemManageService(new SystemManageDAOImpl(factory.Object));
    }

    [Theory]
    [InlineData(false, 0, "OPEN", "editor")]
    [InlineData(false, 7, null, "editor")]
    [InlineData(false, 7, "", "editor")]
    [InlineData(false, 7, "INVALID", "editor")]
    [InlineData(false, 7, "OPEN", null)]
    [InlineData(false, 7, "CLOSE", "")]
    [InlineData(true, 0, "", "editor")]
    [InlineData(true, 7, "", null)]
    [InlineData(true, 7, "", "")]
    public async Task InvalidStatusAndDeleteRequestsPreserveCompleteResponseEnvelope(bool delete, int hallId, string? action, string? actor)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        var service = CreateService(helper);
        var response = delete
            ? await service.HallManage_Delete(new HallManageDelete_RequestData { HallId = hallId, DeletedBy = actor })
            : await service.HallManage_ChangeStatus(new HallManageChangeStatus_RequestData { HallId = hallId, Action = action, UpdatedBy = actor });
        var expected = new DataResponsive
        {
            ResponseCode = EResponseCode.INPUT_EMPTY_OR_INVALID.Id,
            Description = EResponseCode.INPUT_EMPTY_OR_INVALID.Name
        };

        Assert.Equal(expected.ResponseCode, response.ResponseCode);
        Assert.Equal(expected.Description, response.Description);
        Assert.Null(response.Extend);
        Assert.Null(response.Data);
        Assert.False(response.Status);
        Assert.Equal(JsonConvert.SerializeObject(expected), JsonConvert.SerializeObject(response));
        helper.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(-71, 1, 987)]
    [InlineData(1, -72, 987)]
    [InlineData(1, 1, 0)]
    [InlineData(1, 1, 987)]
    public async Task CreateUsesNewHallIdAndSqlNullThenStopsAtFirstFailure(int insertCode, int importCode, int suppliedTempId)
    {
        var calls = new List<string>();
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_Hall_Save_Wizard", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] parameters) =>
            {
                calls.Add(name);
                Assert.Equal(7, parameters.Single(p => p.ParameterName == "p_VenueId").Value);
                Assert.Equal("Hall", parameters.Single(p => p.ParameterName == "p_HallName").Value);
                Assert.Equal(new[] { "p_HallId", "p_VenueId", "p_HallName", "p_Capacity", "p_Scale", "p_BackgroundImageUrl", "p_Note", "p_Status", "p_SeatTypesJson", "p_UpdatedBy", "p_NewHallId", "p_ResponseCode", "p_ResponseMessage" }, parameters.Select(p => p.ParameterName));
                Assert.Equal(new[] { MySqlDbType.Int32, MySqlDbType.Int32, MySqlDbType.VarChar, MySqlDbType.Int32, MySqlDbType.VarChar, MySqlDbType.VarChar, MySqlDbType.VarChar, MySqlDbType.VarChar, MySqlDbType.LongText, MySqlDbType.VarChar, MySqlDbType.Int32, MySqlDbType.Int32, MySqlDbType.VarChar }, parameters.Select(p => p.MySqlDbType));
                Assert.Equal(0, parameters[0].Value);
                Assert.Equal(350, parameters[3].Value);
                Assert.Equal("350 cho", parameters[4].Value);
                Assert.Equal(DBNull.Value, parameters[5].Value);
                Assert.Equal("UNUSED", parameters[7].Value);
                Assert.Equal("[]", parameters[8].Value);
                Assert.Equal("editor", parameters[9].Value);
                Assert.Equal(255, parameters[12].Size);
                parameters.Single(p => p.ParameterName == "p_NewHallId").Value = 42;
                parameters.Single(p => p.ParameterName == "p_ResponseCode").Value = insertCode;
                parameters.Single(p => p.ParameterName == "p_ResponseMessage").Value = "insert-result";
                return 1;
            });
        if (insertCode > 0)
        {
            helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_Hall_ImportSeatMap", It.IsAny<MySqlParameter[]>()))
                .Returns((string name, MySqlParameter[] parameters) =>
                {
                    Assert.Equal(new[] { "CMS_SP_Hall_Save_Wizard" }, calls);
                    calls.Add(name);
                    Assert.Equal(42, parameters.Single(p => p.ParameterName == "p_HallId").Value);
                    Assert.Equal(DBNull.Value, parameters.Single(p => p.ParameterName == "p_TempHallId").Value);
                    Assert.Equal("[{\"SeatId\":9}]", parameters.Single(p => p.ParameterName == "p_SeatsJson").Value);
                    Assert.Equal("SAVE", parameters.Single(p => p.ParameterName == "p_Mode").Value);
                    Assert.Equal("editor", parameters.Single(p => p.ParameterName == "p_UpdatedBy").Value);
                    Assert.Equal(MySqlDbType.Int64, parameters.Single(p => p.ParameterName == "p_ResponseCode").MySqlDbType);
                    Assert.Equal(500, parameters.Single(p => p.ParameterName == "p_ResponseMessage").Size);
                    parameters.Single(p => p.ParameterName == "p_ResponseCode").Value = (long)importCode;
                    parameters.Single(p => p.ParameterName == "p_ResponseMessage").Value = "import-result";
                    return 1;
                });
        }

        var response = await CreateService(helper).HallManage_Insert(new()
        {
            VenueId = 7, HallName = "Hall", Scale = "350 cho", Capacity = 350, BackgroundImageUrl = "blob:local-preview", TempHallId = suppliedTempId, Note = "Note", CreatedBy = "editor",
            SeatTypesJson = "[]", SeatsJson = "[{\"SeatId\":9}]"
        });
        Assert.Equal(insertCode <= 0 ? insertCode : importCode <= 0 ? importCode : 1, response.ResponseCode);
        if (insertCode <= 0 || importCode <= 0)
        {
            Assert.Equal(insertCode <= 0 ? "insert-result" : "import-result", response.Description);
        }
        else
        {
            Assert.Equal(42, response.Data.NewHallID);
        }
        Assert.Equal(insertCode <= 0 ? new[] { "CMS_SP_Hall_Save_Wizard" }
            : new[] { "CMS_SP_Hall_Save_Wizard", "CMS_SP_Hall_ImportSeatMap" }, calls);
        helper.VerifyAll();
        helper.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(-81, 1, 987)]
    [InlineData(1, -82, 987)]
    [InlineData(1, 1, 987)]
    [InlineData(1, 1, 0)]
    public async Task EditPreservesTempIdAndStopsAtFirstFailure(int updateCode, int importCode, int tempId)
    {
        var calls = new List<string>();
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetInstanceSP<HallManageDetail>("CMS_SP_Hall_GetById", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = 1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "read-ok";
                return new() { HallId = 42, StoredStatus = "IN_USE", DisplayStatus = "UNUSED", BackgroundImageUrl = "/existing.png", SeatMapJson = "[{\"RowName\":\"A\",\"SeatNumber\":1}]" };
            });
        helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_Hall_Save_Wizard", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] parameters) =>
            {
                calls.Add(name);
                Assert.Equal(42, parameters.Single(p => p.ParameterName == "p_HallId").Value);
                Assert.Equal(7, parameters.Single(p => p.ParameterName == "p_VenueId").Value);
                Assert.Equal("350 cho", parameters.Single(p => p.ParameterName == "p_Scale").Value);
                Assert.Equal("IN_USE", parameters.Single(p => p.ParameterName == "p_Status").Value);
                Assert.Equal("/existing.png", parameters.Single(p => p.ParameterName == "p_BackgroundImageUrl").Value);
                Assert.Equal("[]", parameters.Single(p => p.ParameterName == "p_SeatTypesJson").Value);
                Assert.Equal(MySqlDbType.Int32, parameters.Single(p => p.ParameterName == "p_ResponseCode").MySqlDbType);
                Assert.Equal(255, parameters.Single(p => p.ParameterName == "p_ResponseMessage").Size);
                parameters.Single(p => p.ParameterName == "p_NewHallId").Value = 999;
                parameters.Single(p => p.ParameterName == "p_ResponseCode").Value = updateCode;
                parameters.Single(p => p.ParameterName == "p_ResponseMessage").Value = "update-result";
                return 1;
            });
        if (updateCode > 0)
        {
            helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_Hall_ImportSeatMap", It.IsAny<MySqlParameter[]>()))
                .Returns((string name, MySqlParameter[] parameters) =>
                {
                    Assert.Equal(new[] { "CMS_SP_Hall_Save_Wizard" }, calls);
                    calls.Add(name);
                    Assert.Equal(42, parameters.Single(p => p.ParameterName == "p_HallId").Value);
                    Assert.Equal(tempId, parameters.Single(p => p.ParameterName == "p_TempHallId").Value);
                    Assert.Equal("[{\"RowName\":\"A\",\"SeatNumber\":1}]", parameters.Single(p => p.ParameterName == "p_SeatsJson").Value);
                    Assert.Equal(MySqlDbType.Int64, parameters.Single(p => p.ParameterName == "p_ResponseCode").MySqlDbType);
                    Assert.Equal(500, parameters.Single(p => p.ParameterName == "p_ResponseMessage").Size);
                    parameters.Single(p => p.ParameterName == "p_ResponseCode").Value = (long)importCode;
                    parameters.Single(p => p.ParameterName == "p_ResponseMessage").Value = "import-result";
                    return 1;
                });
        }

        var response = await CreateService(helper).HallManage_Update(new()
        {
            HallId = 42, VenueId = 7, Scale = "350 cho", Capacity = 1, BackgroundImageUrl = "", TempHallId = tempId, HallName = "Hall", UpdatedBy = "editor",
            SeatTypesJson = "[]", SeatsJson = "[{\"RowName\":\"A\",\"SeatNumber\":1}]",
            SeatMapEditIntentJson = "{\"OriginalSeatKeys\":[\"A:1\"],\"RemovedSeatKeys\":[]}"
        });
        Assert.Equal(updateCode <= 0 ? updateCode : importCode <= 0 ? importCode : 1, response.ResponseCode);
        if (updateCode <= 0 || importCode <= 0)
        {
            Assert.Equal(updateCode <= 0 ? "update-result" : "import-result", response.Description);
        }
        Assert.Equal(updateCode <= 0 ? new[] { "CMS_SP_Hall_Save_Wizard" }
            : new[] { "CMS_SP_Hall_Save_Wizard", "CMS_SP_Hall_ImportSeatMap" }, calls);
        helper.VerifyAll();
        helper.VerifyNoOtherCalls();
    }

    [Fact]
    public void OmittedImportTempIdRetainsExistingZeroDefault()
    {
        Assert.Equal(0, JsonConvert.DeserializeObject<HallImportSeatMap_RequestData>("{}")!.TempHallId);
        Assert.Equal(0, JsonConvert.DeserializeObject<HallImportSeatMap_DbReq>("{}")!.TempHallId);
    }

    [Fact]
    public async Task CmsCreateIgnoresSuppliedTempIdAndReportsApiFailure()
    {
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            { new Claim("UserData", "{\"UserID\":7,\"Username\":\"editor\"}") }, "test"))
        } });
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        client.Setup(x => x.HallManage_Insert(It.Is<Request.HallManageInsert>(r =>
            r.VenueId == 7 && r.Scale == "350 cho" && r.Capacity == 350 && r.BackgroundImageUrl == null && r.TempHallId == 0 && r.HallName == "Hall" && r.SeatsJson == "[]")))
            .ReturnsAsync(new DataResponsive<Response.HallManageInsert>().returnData(-72, "import-result"));
        var controller = new CMS.Controllers.SystemManageController(null!, client.Object, null!, null!);
        var result = Assert.IsType<JsonResult>(await controller.HallManage_Insert(new()
        {
            VenueId = 7, HallName = "Hall", Scale = "350 cho", Capacity = 350, TempHallId = 987, SeatTypesJson = "[]", SeatsJson = "[]"
        }));
        var response = Assert.IsType<Lib.Utils.Models.ResponseData>(result.Value);
        Assert.Equal(-72, response.ResponseCode);
        Assert.Equal("import-result", response.Description);
        client.VerifyAll();
        client.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task InvalidCreateVenueStopsBeforeDao(int venueId)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        var response = await CreateService(helper).HallManage_Insert(new()
        {
            VenueId = venueId, HallName = "Hall", SeatTypesJson = "[]", SeatsJson = "[]"
        });
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, response.ResponseCode);
        helper.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(null)]
    public async Task SuccessfulCreateWithInvalidNewIdStopsBeforeImport(int? newId)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_Hall_Save_Wizard", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                pars.Single(p => p.ParameterName == "p_NewHallId").Value = (object?)newId ?? DBNull.Value;
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = 1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "save-ok";
                return 1;
            });
        var response = await CreateService(helper).HallManage_Insert(new()
        {
            VenueId = 7, HallName = "Hall", Scale = "350 cho", SeatTypesJson = "[]", SeatsJson = "[]"
        });
        Assert.True(response.ResponseCode < 0);
        Assert.Null(response.Data);
        helper.VerifyAll();
        helper.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("UNUSED", null, "/existing.png")]
    [InlineData("IN_USE", "", "/existing.png")]
    [InlineData("CLOSED", "blob:local", "/existing.png")]
    [InlineData("UNUSED", "data:image/png;base64,AA", "/existing.png")]
    [InlineData("UNUSED", "https://cdn.example/hall.png", "https://cdn.example/hall.png")]
    [InlineData("UNUSED", "/server.png", "/server.png")]
    public async Task EditUsesCanonicalStoredStatusAndSafeBackground(string storedStatus, string? suppliedBackground, string expectedBackground)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetInstanceSP<HallManageDetail>("CMS_SP_Hall_GetById", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                pars[1].Value = 1;
                pars[2].Value = "detail-ok";
                return new() { HallId = 42, StoredStatus = storedStatus, DisplayStatus = "CHUA_SD", BackgroundImageUrl = "/existing.png", SeatMapJson = "[]" };
            });
        helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_Hall_Save_Wizard", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                Assert.Equal(storedStatus, pars.Single(p => p.ParameterName == "p_Status").Value);
                Assert.Equal(expectedBackground, pars.Single(p => p.ParameterName == "p_BackgroundImageUrl").Value);
                Assert.Equal(9, pars.Single(p => p.ParameterName == "p_VenueId").Value);
                Assert.Equal("changed scale", pars.Single(p => p.ParameterName == "p_Scale").Value);
                Assert.Equal("[{\"SeatTypeName\":\"VIP\",\"DefaultPrice\":300000}]", pars.Single(p => p.ParameterName == "p_SeatTypesJson").Value);
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = -6;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "category still referenced";
                return 1;
            });
        var response = await CreateService(helper).HallManage_Update(new()
        {
            HallId = 42, VenueId = 9, HallName = "Hall", Scale = "changed scale", BackgroundImageUrl = suppliedBackground,
            SeatTypesJson = "[{\"SeatTypeName\":\"VIP\",\"DefaultPrice\":300000}]", SeatsJson = "[{\"RowName\":\"A\",\"SeatNumber\":1}]", Capacity = 1, UpdatedBy = "editor",
            SeatMapEditIntentJson = "{\"OriginalSeatKeys\":[],\"RemovedSeatKeys\":[]}"
        });
        Assert.Equal(-6, response.ResponseCode);
        Assert.Equal("category still referenced", response.Description);
        helper.VerifyAll();
        helper.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("blob:preview", null)]
    [InlineData("data:image/png;base64,AA", null)]
    [InlineData("https://cdn.example/hall.png", "https://cdn.example/hall.png")]
    [InlineData("/server.png", "/server.png")]
    public async Task CreatePassesOnlyServerBackgroundUrl(string? supplied, string? expected)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_Hall_Save_Wizard", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                Assert.Equal((object?)expected ?? DBNull.Value, pars.Single(p => p.ParameterName == "p_BackgroundImageUrl").Value);
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = -7;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "save-rejected";
                return 1;
            });
        var response = await CreateService(helper).HallManage_Insert(new()
        {
            VenueId = 7, HallName = "Hall", Scale = "350 cho", BackgroundImageUrl = supplied, SeatTypesJson = "[]", SeatsJson = "[]"
        });
        Assert.Equal(-7, response.ResponseCode);
        Assert.Equal("save-rejected", response.Description);
        helper.VerifyAll();
        helper.VerifyNoOtherCalls();
    }

}
