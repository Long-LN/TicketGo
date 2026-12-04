using APIClient.Ticket.CDN.IAPIClient;
using Newtonsoft.Json;
using Model.Admin;
using Service.Admin.Service;
using Request = APIClient.Ticket.Admin.Models.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Moq;
using MySqlConnector;
using MySQLHelpers;
using Xunit;

namespace Security.Tests;

public class ShowDaoTests
{
    private static ShowDAOImpl CreateDao(Mock<IMySQLHelper> helper)
    {
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ImageUrlOptions:ImageRootUrl"] = ContentSecurityTests.Root,
            ["ConnectionStrings:Ticket"] = Encrypt.TripleDESEncrypt("Legacy@Ticket", "test-only")
        }).Build();
        var factory = new Mock<IMySQLHelperFactory>(MockBehavior.Strict);
        factory.Setup(x => x.GetOrAddDBHelper("Ticket", "test-only")).Returns(helper.Object);
        return new ShowDAOImpl(factory.Object);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void ListMapsOptionalFiltersAndKeepsSingleResult(bool hasFrom, bool hasTo)
    {
        var from = hasFrom ? new DateTime(2026, 9, 1, 10, 0, 0) : (DateTime?)null;
        var to = hasTo ? new DateTime(2026, 9, 2, 20, 0, 0) : (DateTime?)null;
        var showType = hasFrom ? "1,2,5" : null;
        int? categoryId = hasTo ? 3 : null;
        var audience = hasFrom ? new string('A', 100) : null;
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetListSP<ShowGenaralDto>("CMS_SP_Show_GetList", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                Assert.Equal(new[] { "p_Keyword", "p_ShowType", "p_TargetAudience", "p_CategoryId", "p_Status",
                    "p_FromDate", "p_ToDate", "p_PageIndex", "p_PageSize", "p_ReturnResultSet",
                    "p_TotalRecords", "p_ResponseCode", "p_ResponseMessage" }, pars.Select(p => p.ParameterName));
                var values = pars.ToDictionary(p => p.ParameterName, p => p.Value);
                Assert.Equal("Show", values["p_Keyword"]);
                Assert.Equal("ON_SALE", values["p_Status"]);
                Assert.Equal((object?)categoryId ?? DBNull.Value, values["p_CategoryId"]);
                Assert.Equal((object?)showType ?? DBNull.Value, values["p_ShowType"]);
                Assert.Equal(2, values["p_PageIndex"]);
                Assert.Equal(10, values["p_PageSize"]);
                Assert.Equal((object?)audience ?? DBNull.Value, values["p_TargetAudience"]);
                Assert.Equal((object?)from ?? DBNull.Value, values["p_FromDate"]);
                Assert.Equal((object?)to ?? DBNull.Value, values["p_ToDate"]);
                Assert.Equal(1, values["p_ReturnResultSet"]);
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = 1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "ok";
                pars.Single(p => p.ParameterName == "p_TotalRecords").Value = 1;
                return new() { new() { TargetAudience = audience, CategoryNames = "Music", FirstScheduleTime = from, LastScheduleTime = to } };
            });
        var result = CreateDao(helper).GetShowList(new()
        {
            Keyword = "Show", Status = "ON_SALE", ShowType = showType, CategoryId = categoryId, PageIndex = 2, PageSize = 10,
            TargetAudience = audience, FromDate = from, ToDate = to
        });
        Assert.Equal(1, result.ResponseCode);
        Assert.Equal("ok", result.ResponseMessage);
        Assert.Equal(1, result.TotalRecords);
        var show = Assert.Single(result.Shows);
        Assert.Equal(audience, show.TargetAudience);
        Assert.Equal("Music", show.CategoryNames);
        Assert.Equal(from, show.FirstScheduleTime);
        Assert.Equal(to, show.LastScheduleTime);
        Assert.Null(show.ScheduleCount);
        helper.VerifyAll();
    }

    [Theory]
    [InlineData(1, true, false)]
    [InlineData(1, false, true)]
    [InlineData(-2, true, false)]
    public async Task DetailMapsSingleRowJsonAndRestoresEditSelection(int code, bool onlineSale, bool offlineSale)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        var show = new ShowDto
        {
            ShowID = 7, ShowType = "1,2,5", TargetAudience = new string('A', 100),
            IsOnlineSale = onlineSale, IsOfflineSale = offlineSale,
            SubTitle = "Subtitle", Producer = "Producer", SuitableVenue = "Venue", WorkOrigin = "Origin",
            CoreValuesJson = "[1]", RolesJson = "[]",
            FirstScheduleTime = new(2026, 10, 31, 12, 30, 0), LastScheduleTime = new(2026, 10, 31, 13, 40, 0)
        };
        var image = ContentSecurityTests.Root + "Shows/S1/a.jpg";
        show.CategoryIdsJson = "[{\"CategoryID\":1,\"CategoryName\":\"One\"},{\"CategoryID\":2},{\"CategoryID\":5}]";
        show.GalleryJson = JsonConvert.SerializeObject(new[] { new ShowGalleryInfo { ImageID = 2, ImageUrl = image, DisplayOrder = 1 } });
        helper.Setup(x => x.GetInstanceSP<ShowDto>("CMS_SP_Show_GetById", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                Assert.Equal(7, pars.Single(p => p.ParameterName == "p_ShowID").Value);
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = code;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "procedure message";
                return code > 0 ? show : null!;
            });
        var result = await new ShowService(CreateDao(helper), Mock.Of<IMediaClient>()).GetDetailShow(new() { ShowID = 7 });
        Assert.Equal(code, result.ResponseCode);
        Assert.Equal("procedure message", result.Description);
        if (code > 0)
        {
            var client = JsonConvert.DeserializeObject<DataResponsive<Response.ShowGetDetail>>(JsonConvert.SerializeObject(result))!;
            var detail = client.Data.ShowInfo;
            Assert.Equal(7, detail.ShowID);
            Assert.Equal(new[] { 1, 2, 5 }, detail.CategoryIdsJson);
            Assert.Equal("1,2,5", detail.ShowType);
            Assert.Equal(new[] { image }, detail.GalleryUrlsJson);
            Assert.Equal(show.TargetAudience, detail.Audience);
            Assert.Equal(onlineSale, result.Data.ShowInfo.IsOnlineSale);
            Assert.Equal(offlineSale, result.Data.ShowInfo.IsOfflineSale);
            Assert.Equal(onlineSale, detail.IsOnlineSale);
            Assert.Equal(offlineSale, detail.IsOfflineSale);
            Assert.Equal("Subtitle", detail.SubTitle);
            Assert.Equal("Producer", detail.Producer);
            Assert.Equal("Venue", detail.SuitableVenue);
            Assert.Equal("Origin", detail.WorkOrigin);
            Assert.Equal("[1]", detail.CoreValuesJson);
            Assert.Equal("[]", detail.RolesJson);
            Assert.Equal(show.FirstScheduleTime, detail.FirstScheduleTime);
            Assert.Equal(show.LastScheduleTime, detail.LastScheduleTime);
        }
        else
        {
            Assert.Null(result.Data);
        }
        helper.VerifyAll();
    }

    [Theory]
    [InlineData(null, null, true)]
    [InlineData("", "", true)]
    [InlineData(" ", " ", true)]
    [InlineData("[]", "[]", true)]
    [InlineData("null", "null", true)]
    [InlineData("{broken", "[]", false)]
    [InlineData("[]", "{broken", false)]
    public async Task DetailHandlesEmptyJsonAndRejectsMalformedJson(string? categories, string? gallery, bool success)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetInstanceSP<ShowDto>("CMS_SP_Show_GetById", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = 1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "found";
                return new ShowDto { ShowID = 7, ShowType = "1,2,5", CategoryIdsJson = categories, GalleryJson = gallery };
            });
        var result = await new ShowService(CreateDao(helper), Mock.Of<IMediaClient>()).GetDetailShow(new() { ShowID = 7 });
        if (success)
        {
            Assert.Equal(1, result.ResponseCode);
            Assert.Empty(result.Data.ShowInfo.CategoryIdsJson);
            Assert.Empty(result.Data.ShowInfo.GalleryUrlsJson);
        }
        else
        {
            Assert.Equal(Lib.Utils.Enum.EResponseCode.EXCEPTION.Id, result.ResponseCode);
            Assert.Null(result.Data);
        }
        helper.VerifyAll();
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(false, 100)]
    [InlineData(true, null)]
    [InlineData(true, 100)]
    public async Task WritesEncodeCategoriesAndMapUpdatedContract(bool update, int? length)
    {
        Assert.Null(typeof(InsertShowRequest).GetProperty("Duration"));
        Assert.Null(typeof(UpdateShowRequest).GetProperty("Duration"));
        var audience = length.HasValue ? new string('A', length.Value) : null;
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        var procedure = update ? "CMS_SP_Show_Update" : "CMS_SP_Show_Insert";
        var input = new Request.ShowInsert
        {
            ShowCode = length.HasValue ? "" : null, ShowName = new string('N', 100),
            CategoryIdsJson = new() { 1, 2, 5 }, Audience = audience,
            SubTitle = length.HasValue ? "Subtitle" : null, Producer = length.HasValue ? "Producer" : null,
            SuitableVenue = length.HasValue ? "Venue" : null, WorkOrigin = length.HasValue ? "Origin" : null,
            CoreValuesJson = length.HasValue ? "[ { \"value\": 1 } ]" : null,
            RolesJson = length.HasValue ? "[]" : null,
            GalleryUrlsJson = new() { ContentSecurityTests.Root + "Shows/S1/a.jpg" },
            Description = "<p>Content</p><script>alert(1)</script>"
        };
        helper.Setup(x => x.ExecuteNonQuerySP(procedure, It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                var values = pars.ToDictionary(p => p.ParameterName, p => p.Value);
                Assert.Equal("1,2,5", values["p_ShowType"]);
                Assert.Equal("[1,2,5]", values["p_CategoryIdsJson"]);
                Assert.Equal((object?)input.ShowCode ?? DBNull.Value, values["p_ShowCode"]);
                Assert.Equal(input.ShowName, values["p_ShowName"]);
                Assert.Equal((object?)audience ?? DBNull.Value, values["p_TargetAudience"]);
                Assert.Equal((object?)input.SubTitle ?? DBNull.Value, values["p_SubTitle"]);
                Assert.Equal((object?)input.Producer ?? DBNull.Value, values["p_Producer"]);
                Assert.Equal((object?)input.SuitableVenue ?? DBNull.Value, values["p_SuitableVenue"]);
                Assert.Equal((object?)input.WorkOrigin ?? DBNull.Value, values["p_WorkOrigin"]);
                Assert.Equal((object?)input.CoreValuesJson ?? DBNull.Value, values["p_CoreValuesJson"]);
                Assert.Equal((object?)input.RolesJson ?? DBNull.Value, values["p_RolesJson"]);
                Assert.Equal(DBNull.Value, values["p_Duration"]);
                Assert.False(values.ContainsKey("p_ExpectedStartDate"));
                Assert.False(values.ContainsKey("p_ExpectedEndDate"));
                var expectedInputs = new List<string>();
                if (update)
                {
                    expectedInputs.Add("p_ShowID");
                }
                expectedInputs.AddRange(new[] { "p_ShowCode", "p_ShowName", "p_SubTitle", "p_ShowType", "p_TargetAudience",
                    "p_Producer", "p_SuitableVenue", "p_WorkOrigin", "p_ShortDescription", "p_Description",
                    "p_CoreValuesJson", "p_RolesJson" });
                if (!update)
                {
                    expectedInputs.Add("p_Status");
                }
                expectedInputs.AddRange(new[] { "p_Director", "p_Performers", "p_AvatarUrl", "p_PosterUrl", "p_TrailerUrl",
                    "p_Duration", "p_CategoryIdsJson", "p_GalleryUrlsJson", update ? "p_ModifiedBy" : "p_CreatedBy" });
                Assert.Equal(expectedInputs, pars.Where(p => p.Direction == System.Data.ParameterDirection.Input).Select(p => p.ParameterName));
                Assert.Equal(update ? new[] { "p_ResponseCode", "p_ResponseMessage" } : new[] { "p_NewShowID", "p_ResponseCode", "p_ResponseMessage" },
                    pars.Where(p => p.Direction == System.Data.ParameterDirection.Output).Select(p => p.ParameterName));
                Assert.Equal(MySqlDbType.Int32, pars.Single(p => p.ParameterName == "p_ResponseCode").MySqlDbType);
                Assert.Equal(200, pars.Single(p => p.ParameterName == "p_ResponseMessage").Size);
                Assert.Null(values["p_AvatarUrl"]);
                Assert.DoesNotContain("<script", Assert.IsType<string>(values["p_Description"]));
                Assert.Equal(JsonConvert.SerializeObject(input.GalleryUrlsJson), values["p_GalleryUrlsJson"]);
                if (update)
                {
                    Assert.False(values.ContainsKey("p_Status"));
                }
                else
                {
                    Assert.Equal("DRAFT", values["p_Status"]);
                    pars.Single(p => p.ParameterName == "p_NewShowID").Value = 42;
                }
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = length.HasValue ? 1 : -99;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "write result";
                return 0;
            });
        if (update)
        {
            helper.Setup(x => x.GetInstanceSP<ShowDto>("CMS_SP_Show_GetById", It.IsAny<MySqlParameter[]>()))
                .Returns((string name, MySqlParameter[] pars) =>
                {
                    pars.Single(p => p.ParameterName == "p_ResponseCode").Value = 1;
                    pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "found";
                    return new ShowDto { ShowID = 7, Status = "DRAFT" };
                });
        }
        var service = new ShowService(CreateDao(helper), Mock.Of<IMediaClient>());
        if (update)
        {
            var client = JsonConvert.DeserializeObject<Request.ShowUpdate>(JsonConvert.SerializeObject(input))!;
            client.ShowID = 7;
            var request = JsonConvert.DeserializeObject<ShowUpdate_RequestData>(JsonConvert.SerializeObject(client))!;
            var result = await service.UpdateShow(request);
            Assert.Equal(length.HasValue ? 1 : -99, result.ResponseCode);
            Assert.Equal("write result", result.Description);
        }
        else
        {
            var request = JsonConvert.DeserializeObject<ShowInsert_RequestData>(JsonConvert.SerializeObject(input))!;
            var result = await service.InsertShow(request);
            Assert.Equal(length.HasValue ? 1 : -99, result.ResponseCode);
            Assert.Equal("write result", result.Description);
            if (length.HasValue)
            {
                Assert.Equal(42, result.Data.NewShowID);
            }
        }
        helper.VerifyAll();
    }

    [Theory]
    [InlineData("omitted")]
    [InlineData("null")]
    [InlineData("empty")]
    [InlineData("items")]
    public async Task UpdateGalleryPreservesAllThreeStatesThroughDao(string mode)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetInstanceSP<ShowDto>("CMS_SP_Show_GetById", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = 1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "found";
                return new ShowDto { ShowID = 7, Status = "DRAFT" };
            });
        var image = ContentSecurityTests.Root + "Shows/S1/gallery.jpg";
        object expected = mode == "items" ? JsonConvert.SerializeObject(new[] { image })
            : mode == "empty" ? "[]" : DBNull.Value;
        helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_Show_Update", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                Assert.Equal(expected, pars.Single(p => p.ParameterName == "p_GalleryUrlsJson").Value);
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = 1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "updated";
                return 0;
            });
        var client = new Request.ShowUpdate
        {
            ShowID = 7, ShowName = "Show", CategoryIdsJson = new() { 1, 2, 5 },
            GalleryUrlsJson = mode == "items" ? new() { image } : mode == "empty" ? new() : null
        };
        var json = Newtonsoft.Json.Linq.JObject.FromObject(client);
        if (mode == "omitted")
        {
            json.Remove("GalleryUrlsJson");
        }
        var result = await new ShowService(CreateDao(helper), Mock.Of<IMediaClient>()).UpdateShow(json.ToObject<ShowUpdate_RequestData>()!);
        Assert.Equal(1, result.ResponseCode);
        Assert.Equal("updated", result.Description);
        helper.VerifyAll();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-2)]
    public async Task DeleteResultReachesServiceAfterSingleResultPreRead(int code)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetInstanceSP<ShowDto>("CMS_SP_Show_GetById", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = 1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "found";
                return new ShowDto { ShowID = 7 };
            });
        helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_Show_Delete", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                Assert.Equal(7, pars.Single(p => p.ParameterName == "p_ShowID").Value);
                Assert.Equal("editor", pars.Single(p => p.ParameterName == "p_ModifiedBy").Value);
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = code;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "database result";
                return 0;
            });
        var service = new Service.Admin.Service.ShowService(CreateDao(helper), Mock.Of<IMediaClient>());
        var result = await service.DeleteShow(new() { ShowID = 7, ModifiedBy = "editor" });
        Assert.Equal(code, result.ResponseCode);
        Assert.Equal("database result", result.Description);
        helper.Verify(x => x.ExecuteNonQuerySP("CMS_SP_Show_Delete", It.IsAny<MySqlParameter[]>()), Times.Once());
        helper.Verify(x => x.GetInstanceSP<ShowDto>("CMS_SP_Show_GetById", It.IsAny<MySqlParameter[]>()), Times.Once());
        helper.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("DRAFT")]
    [InlineData("READY")]
    [InlineData("UPCOMING")]
    [InlineData("ON_SALE")]
    [InlineData("RUNNING")]
    [InlineData("ENDED")]
    [InlineData("CLOSED")]
    public void StatusTokensAndRejectionsPassThroughUnchanged(string status)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_Show_ChangeStatus", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] pars) =>
            {
                Assert.Equal(status, pars.Single(p => p.ParameterName == "p_Status").Value);
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = -2;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "constraint";
                return 0;
            });
        var result = CreateDao(helper).ChangeStatus(new() { ShowID = 7, Status = status });
        Assert.Equal(-2, result.ResponseCode);
        Assert.Equal("constraint", result.ResponseMessage);
        helper.VerifyAll();
    }
}
