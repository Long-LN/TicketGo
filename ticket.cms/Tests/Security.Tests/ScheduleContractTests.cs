using System.Collections;
using System.Data;
using System.Net;
using APIClient.Ticket.Admin.APIClient;
using APIClient.Ticket.Admin.IAPIClient;
using CMS.Controllers;
using CMS.Helpers;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Model.Admin;
using Moq;
using MySqlConnector;
using MySQLHelpers;
using Service.Admin.Service;
using Xunit;
using Request = APIClient.Ticket.Admin.Models.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin;

namespace Security.Tests;

public class ScheduleContractTests
{
    private static ScheduleDAOImpl CreateDao(Mock<IMySQLHelper> helper)
    {
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Ticket"] = Encrypt.TripleDESEncrypt("Legacy@Ticket", "test-only")
        }).Build();
        var factory = new Mock<IMySQLHelperFactory>(MockBehavior.Strict);
        factory.Setup(x => x.GetOrAddDBHelper("Ticket", "test-only")).Returns(helper.Object);
        return new ScheduleDAOImpl(factory.Object);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    public void ListBindsHallRequestsRowsAndPreservesDatabaseFailure(int? hallId)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetListSP<ScheduleDto>("CMS_SP_Schedule_GetList", It.IsAny<MySqlParameter[]>()))
            .Returns((string _, MySqlParameter[] pars) =>
            {
                Assert.Equal(new[] { "p_ShowID", "p_HallId", "p_Keyword", "p_Status", "p_FromDate", "p_ToDate", "p_PageIndex", "p_PageSize", "p_ReturnResultSet", "p_TotalRecords", "p_ResponseCode", "p_ResponseMessage" }, pars.Select(p => p.ParameterName));
                Assert.Equal(hallId.HasValue ? (object)hallId.Value : DBNull.Value, pars.Single(p => p.ParameterName == "p_HallId").Value);
                Assert.Equal(true, pars.Single(p => p.ParameterName == "p_ReturnResultSet").Value);
                Assert.Equal(255, pars.Single(p => p.ParameterName == "p_ResponseMessage").Size);
                pars.Single(p => p.ParameterName == "p_TotalRecords").Value = 0;
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = -99;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "database failure";
                return new List<ScheduleDto>();
            });
        var result = CreateDao(helper).GetScheduleList(new GetScheduleListRequest { HallId = hallId });
        Assert.Equal(-99L, result.ResponseCode);
        Assert.Equal("database failure", result.ResponseMessage);
        Assert.Empty(result.Schedules);
    }

    [Fact]
    public void DetailMapsFiveSetsIncludingLockedSeats()
    {
        var locked = new List<ScheduleLockedSeatDto> { new() { ShowSeatID = 9, Status = "BLOCKED" } };
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetMultipleListsSP("CMS_SP_Schedule_GetById", It.IsAny<MySqlParameter[]>(), It.IsAny<Type[]>()))
            .Returns((string _, MySqlParameter[] pars, Type[] types) =>
            {
                Assert.Equal(new[] { typeof(ScheduleDto), typeof(SeatPriceDto), typeof(DynamicRuleDto), typeof(ActionLogDto), typeof(ScheduleLockedSeatDto) }, types);
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = 1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "ok";
                return new List<IList> { new List<ScheduleDto> { new() { ScheduleId = 2, VenueName = "Venue" } }, new List<SeatPriceDto> { new() { HallSeatTypeId = 3, DefaultPrice = 200, Color = "red" } }, new List<DynamicRuleDto> { new() { AdjustmentValue = 5.5m } }, new List<ActionLogDto>(), locked };
            });
        var result = CreateDao(helper).GetScheduleById(new GetScheduleByIdRequest { ScheduleId = 2 });
        Assert.Same(locked, result.LockedSeats);
        Assert.Equal("Venue", result.ScheduleInfo.VenueName);
        Assert.Equal(200L, result.SeatPrices.Single().DefaultPrice);
        Assert.Equal(5.5m, result.DynamicRules.Single().AdjustmentValue);
    }

    [Fact]
    public async Task DetailPreservesNonemptyLockedSeatsThroughAdminAndClientContracts()
    {
        var showSeatId = (long)int.MaxValue + 10;
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetMultipleListsSP("CMS_SP_Schedule_GetById", It.IsAny<MySqlParameter[]>(), It.IsAny<Type[]>()))
            .Returns((string _, MySqlParameter[] pars, Type[] types) =>
            {
                Assert.Equal(typeof(ScheduleLockedSeatDto), types[4]);
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = 1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "ok";
                return new List<IList>
                {
                    new List<ScheduleDto> { new() { ScheduleId = 2 } },
                    new List<SeatPriceDto>(),
                    new List<DynamicRuleDto>(),
                    new List<ActionLogDto>(),
                    new List<ScheduleLockedSeatDto>
                    {
                        new()
                        {
                            ShowSeatID = showSeatId,
                            SeatName = "A1",
                            SeatTypeName = "VIP",
                            Status = "BLOCKED",
                            ReasonBlockSeats = "contract test"
                        }
                    }
                };
            });
        var service = new ScheduleService(CreateDao(helper), null!, null!, null!, null!, null!);
        var controller = new APIs.Admin.Controllers.ScheduleController(service);
        var adminResponse = await controller.GetScheduleById(new ScheduleGetById_RequestData { ScheduleId = 2 });
        Assert.True(adminResponse.ResponseCode > 0);
        Assert.Equal(showSeatId, Assert.Single(adminResponse.Data.LockedSeats).ShowSeatID);

        var json = System.Text.Json.JsonSerializer.Serialize(adminResponse);
        using var http = new HttpClient(new ResponseHandler(json)) { BaseAddress = new Uri("https://admin.test/") };
        var result = await new ScheduleClient(http).GetScheduleById(new Request.ScheduleGetById { ScheduleId = 2 });
        var lockedSeat = Assert.Single(result.Data.LockedSeats);
        Assert.Equal(showSeatId, lockedSeat.ShowSeatID);
        Assert.Equal("A1", lockedSeat.SeatName);
        Assert.Equal("VIP", lockedSeat.SeatTypeName);
        Assert.Equal("BLOCKED", lockedSeat.Status);
        Assert.Equal("contract test", lockedSeat.ReasonBlockSeats);
        helper.VerifyAll();
    }

    [Fact]
    public void MissingDetailPreservesFailureWithoutIndexingAbsentSets()
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetMultipleListsSP("CMS_SP_Schedule_GetById", It.IsAny<MySqlParameter[]>(), It.IsAny<Type[]>()))
            .Returns((string _, MySqlParameter[] pars, Type[] _) =>
            {
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = -1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "not found";
                return new List<IList>();
            });
        var result = CreateDao(helper).GetScheduleById(new GetScheduleByIdRequest { ScheduleId = int.MaxValue });
        Assert.Equal(-1L, result.ResponseCode);
        Assert.Equal("not found", result.ResponseMessage);
    }

    [Fact]
    public void SetPriceKeepsBigintResponseCodeWithoutNarrowing()
    {
        var code = (long)int.MaxValue + 10;
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_Schedule_SetPrice", It.IsAny<MySqlParameter[]>()))
            .Returns((string _, MySqlParameter[] pars) =>
            {
                var output = pars.Single(p => p.ParameterName == "p_ResponseCode");
                Assert.Equal(ParameterDirection.Output, output.Direction);
                Assert.Equal(MySqlDbType.Int64, output.MySqlDbType);
                Assert.Equal(500, pars.Single(p => p.ParameterName == "p_ResponseMessage").Size);
                output.Value = code;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "ok";
                return 0;
            });
        Assert.Equal(code, CreateDao(helper).SetPrice(new SetSchedulePriceRequest()).ResponseCode);
    }

    [Fact]
    public async Task ReadServicePropagatesHallAndDatabaseError()
    {
        var dao = new Mock<IScheduleDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetScheduleList(It.Is<GetScheduleListRequest>(r => r.HallId == 1)))
            .Returns(new GetScheduleListResponse { ResponseCode = -99, ResponseMessage = "database failure" });
        dao.Setup(x => x.GetScheduleCalendar(It.Is<GetScheduleCalendarRequest>(r => r.HallId == 2)))
            .Returns(new GetScheduleCalendarResponse { ResponseCode = 1 });
        var service = new ScheduleService(dao.Object, null!, null!, null!, null!, null!);
        var list = await service.GetScheduleList(new ScheduleGetList_RequestData { HallId = 1 });
        Assert.True(list.ResponseCode <= 0);
        Assert.Equal("database failure", list.Description);
        Assert.Null(list.Data);
        Assert.True((await service.GetScheduleCalendar(new ScheduleGetCalendar_RequestData { HallId = 2 })).ResponseCode > 0);
        dao.VerifyAll();
    }

    [Theory]
    [InlineData(-99L)]
    [InlineData(2147483657L)]
    public async Task ItemsServicePreservesRepresentableCodesAndRejectsOverflow(long code)
    {
        var dao = new Mock<IScheduleDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetItemsForSaleBySchedule(It.IsAny<GetItemsForSaleByScheduleRequest>()))
            .Returns(new GetItemsForSaleByScheduleResponse { ResponseCode = code, ResponseMessage = "database result" });
        var service = new ScheduleService(dao.Object, null!, null!, null!, null!, null!);
        var result = await service.GetItemsForSaleBySchedule(new ScheduleGetItemsForSale_RequestData());
        if (code <= int.MaxValue)
        {
            Assert.Equal(code, (long)result.ResponseCode);
            Assert.Equal("database result", result.Description);
        }
        else
        {
            Assert.True(result.ResponseCode < 0);
            Assert.Null(result.Data);
            Assert.Equal(code.ToString(System.Globalization.CultureInfo.InvariantCulture), result.Extend);
        }
    }

    [Fact]
    public async Task ClientAndCmsPreserveFailedListInsteadOfEmptySuccess()
    {
        using var http = new HttpClient(new ResponseHandler("{\"ResponseCode\":-1,\"Description\":\"database failure\",\"Data\":null}")) { BaseAddress = new Uri("https://admin.test/") };
        var result = await new ScheduleClient(http).GetScheduleList(new Request.ScheduleGetList { HallId = 1 });
        Assert.Equal(-1, result.ResponseCode);
        Assert.Equal("database failure", result.Description);
        Assert.Null(result.Data);
        var client = new Mock<IScheduleClient>(MockBehavior.Strict);
        client.Setup(x => x.GetScheduleList(It.IsAny<Request.ScheduleGetList>())).ReturnsAsync(result);
        var controller = new ScheduleController(client.Object, null!, null!);
        var action = Assert.IsType<ObjectResult>(await controller.ScheduleGetList(new Request.ScheduleGetList()));
        Assert.Equal(502, action.StatusCode);
        Assert.Same(result, action.Value);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void WritesBindCheckInEndTimeAtDeployedPosition(bool update, bool explicitValue)
    {
        DateTime? checkInEnd = explicitValue ? new DateTime(2030, 1, 10, 11, 0, 0) : null;
        var procedure = update ? "CMS_SP_Schedule_Update" : "CMS_SP_Schedule_Insert";
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.ExecuteNonQuerySP(procedure, It.IsAny<MySqlParameter[]>()))
            .Returns((string _, MySqlParameter[] pars) =>
            {
                var names = new List<string>
                {
                    update ? "p_ScheduleId" : "p_ShowID", "p_HallId", "p_StartTime", "p_EndTime",
                    "p_OpenSaleTime", "p_CloseSaleTime", "p_CheckInTime", "p_CheckInEndTime",
                    "p_Duration", "p_ResponsibleStaff", "p_Notes", update ? "p_ModifiedBy" : "p_CreatedBy"
                };
                if (!update)
                {
                    names.Add("p_NewScheduleId");
                    pars.Single(p => p.ParameterName == "p_NewScheduleId").Value = 123;
                }
                names.AddRange(new[] { "p_ResponseCode", "p_ResponseMessage" });
                Assert.Equal(names, pars.Select(p => p.ParameterName));
                Assert.Equal(MySqlDbType.DateTime, pars[7].MySqlDbType);
                Assert.Equal(ParameterDirection.Input, pars[7].Direction);
                Assert.Equal(checkInEnd.HasValue ? (object)checkInEnd.Value : DBNull.Value, pars[7].Value);
                Assert.Equal(update ? MySqlDbType.Int64 : MySqlDbType.Int32, pars.Single(p => p.ParameterName == "p_ResponseCode").MySqlDbType);
                Assert.Equal(update ? 500 : 255, pars.Single(p => p.ParameterName == "p_ResponseMessage").Size);
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = 1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "ok";
                return 0;
            });
        var dao = CreateDao(helper);
        if (update)
        {
            Assert.Equal(1L, dao.UpdateSchedule(new UpdateScheduleRequest { CheckInEndTime = checkInEnd }).ResponseCode);
        }
        else
        {
            Assert.Equal(123, dao.InsertSchedule(new InsertScheduleRequest { CheckInEndTime = checkInEnd }).NewScheduleId);
        }
        helper.VerifyAll();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task DetailsPreserveCheckInEndTime(bool readOnly, bool explicitValue)
    {
        DateTime? checkInEnd = explicitValue ? new DateTime(2030, 10, 1, 20, 0, 0) : null;
        var client = new Mock<IScheduleClient>(MockBehavior.Strict);
        client.Setup(x => x.GetScheduleById(It.IsAny<Request.ScheduleGetById>()))
            .ReturnsAsync(new DataResponsive<Response.ScheduleGetById>
            {
                Status = true,
                Data = new Response.ScheduleGetById
                {
                    ScheduleInfo = new Response.ScheduleDto { ScheduleId = 2, CheckInEndTime = checkInEnd }
                }
            });
        client.Setup(x => x.GetPriceHistory(It.IsAny<Request.ScheduleGetPriceHistory>()))
            .ReturnsAsync(new Response.ScheduleGetPriceHistory());
        var controller = new ScheduleController(client.Object, null!, null!);

        var result = Assert.IsType<PartialViewResult>(await controller.ScheduleGetDetail(
            new Request.ScheduleGetById { ScheduleId = 2 }, readOnly));

        var model = Assert.IsType<CMS.Models.SaveScheduleModel>(result.Model);
        Assert.Equal(checkInEnd, model.CheckInEndTime);
        Assert.Equal(readOnly, (bool)result.ViewData["Readonly"]!);
        client.VerifyAll();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task WriteServicePropagatesNullableCheckInEndTime(bool update, bool explicitValue)
    {
        DateTime? checkInEnd = explicitValue ? new DateTime(2030, 1, 10, 11, 0, 0) : null;
        var dao = new Mock<IScheduleDAO>(MockBehavior.Strict);
        if (update)
        {
            dao.Setup(x => x.UpdateSchedule(It.Is<UpdateScheduleRequest>(r => r.CheckInEndTime == checkInEnd)))
                .Returns(new ScheduleActionResponse { ResponseCode = -2, ResponseMessage = "DB result" });
            dao.Setup(x => x.GetScheduleById(It.IsAny<GetScheduleByIdRequest>()))
                .Returns(new GetScheduleByIdResponse { ResponseCode = -1 });
        }
        else
        {
            dao.Setup(x => x.InsertSchedule(It.Is<InsertScheduleRequest>(r => r.CheckInEndTime == checkInEnd)))
                .Returns(new InsertScheduleResponse { ResponseCode = -2, ResponseMessage = "DB result" });
        }
        var service = new ScheduleService(dao.Object, null!, null!, null!, null!, null!);
        ResponseData result = update
            ? await service.UpdateSchedule(new ScheduleUpdate_RequestData { CheckInEndTime = checkInEnd })
            : await service.InsertSchedule(new ScheduleInsert_RequestData { CheckInEndTime = checkInEnd });
        Assert.Equal("DB result", result.Description);
        Assert.True(result.ResponseCode < 0);
        dao.VerifyAll();
    }

    [Theory]
    [InlineData(false, -1)]
    [InlineData(false, 0)]
    [InlineData(false, 1)]
    [InlineData(true, -1)]
    [InlineData(true, 0)]
    [InlineData(true, 1)]
    public async Task WriteSaleValidationAllowsEqualityAndPreservesDatabaseFailure(bool update, int openOffset)
    {
        var close = new DateTime(2030, 1, 10, 10, 0, 0);
        var dao = new Mock<IScheduleDAO>(MockBehavior.Strict);
        if (openOffset <= 0)
        {
            if (update)
            {
                dao.Setup(x => x.UpdateSchedule(It.IsAny<UpdateScheduleRequest>()))
                    .Returns(new ScheduleActionResponse { ResponseCode = -409, ResponseMessage = "DB rejection" });
                dao.Setup(x => x.GetScheduleById(It.IsAny<GetScheduleByIdRequest>()))
                    .Returns(new GetScheduleByIdResponse { ResponseCode = -1 });
            }
            else
            {
                dao.Setup(x => x.InsertSchedule(It.IsAny<InsertScheduleRequest>()))
                    .Returns(new InsertScheduleResponse { ResponseCode = -409, ResponseMessage = "DB rejection" });
            }
        }
        var service = new ScheduleService(dao.Object, null!, null!, null!, null!, null!);
        ResponseData result = update
            ? await service.UpdateSchedule(new ScheduleUpdate_RequestData { OpenSaleTime = close.AddMinutes(openOffset), CloseSaleTime = close })
            : await service.InsertSchedule(new ScheduleInsert_RequestData { OpenSaleTime = close.AddMinutes(openOffset), CloseSaleTime = close });
        Assert.Equal(Lib.Utils.Enum.EResponseCode.FAIL.Id, result.ResponseCode);
        Assert.Equal(openOffset > 0 ? "Thời gian mở bán không được sau giờ đóng bán" : "DB rejection", result.Description);
        dao.VerifyAll();
    }

    [Theory]
    [InlineData("https://cdn.test/halls/background.png")]
    [InlineData("")]
    [InlineData(null)]
    public async Task SeatMapDecodesDeployedJsonAndPreservesNullableFieldsThroughClient(string? backgroundImageUrl)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetListSP<ScheduleSeatMapJsonDto>("CMS_SP_Schedule_GetSeatMap_JSON", It.IsAny<MySqlParameter[]>()))
            .Returns((string _, MySqlParameter[] pars) =>
            {
                Assert.Equal(new[] { "p_ScheduleId", "p_BackgroundImageUrl", "p_ResponseCode", "p_ResponseMessage" }, pars.Select(p => p.ParameterName));
                var backgroundParameter = pars.Single(p => p.ParameterName == "p_BackgroundImageUrl");
                Assert.Equal(ParameterDirection.Output, backgroundParameter.Direction);
                Assert.Equal(MySqlDbType.VarChar, backgroundParameter.MySqlDbType);
                Assert.Equal(2048, backgroundParameter.Size);
                backgroundParameter.Value = (object?)backgroundImageUrl ?? DBNull.Value;
                Assert.Equal(255, pars.Single(p => p.ParameterName == "p_ResponseMessage").Size);
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = 1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "ok";
                return new List<ScheduleSeatMapJsonDto>
                {
                    new() { SeatMapJson = "[{\"ShowSeatID\":2147483657,\"SeatID\":19,\"SeatName\":\"A19\",\"SeatStatus\":\"BLOCKED\",\"GridRow\":null,\"GridColumn\":null,\"Pos_X\":24.50,\"Pos_Y\":126,\"Width\":40,\"Height\":40}]" }
                };
            });
        var service = new ScheduleService(CreateDao(helper), null!, null!, null!, null!, null!);
        var admin = new APIs.Admin.Controllers.ScheduleController(service);
        var result = await admin.GetSeatMapJson(new ScheduleGetSeatMapJson_RequestData { ScheduleId = 2 });
        using var http = new HttpClient(new ResponseHandler(System.Text.Json.JsonSerializer.Serialize(result))) { BaseAddress = new Uri("https://test.invalid/") };
        var response = await new ScheduleClient(http).GetSeatMapJson(new Request.ScheduleGetSeatMapJson { ScheduleId = 2 });
        Assert.True(response.ResponseCode > 0);
        Assert.Equal(backgroundImageUrl, response.Data.BackgroundImageUrl);
        var seat = Assert.Single(response.Data.Seats);
        Assert.Equal(2147483657L, seat.ShowSeatID);
        Assert.Equal("A19", seat.SeatName);
        Assert.Equal("BLOCKED", seat.SeatStatus);
        Assert.Equal(24.50m, seat.Pos_X);
        Assert.Null(seat.GridRow);
        Assert.Null(seat.GridColumn);
        Assert.Null(seat.CurrentPrice);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("bad-json")]
    [InlineData("null")]
    [InlineData(null)]
    public async Task SeatMapAcceptsEmptyArrayButDoesNotHideInvalidSuccessPayload(string? json)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetListSP<ScheduleSeatMapJsonDto>("CMS_SP_Schedule_GetSeatMap_JSON", It.IsAny<MySqlParameter[]>()))
            .Returns((string _, MySqlParameter[] pars) =>
            {
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = 1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "ok";
                return new List<ScheduleSeatMapJsonDto> { new() { SeatMapJson = json! } };
            });
        var service = new ScheduleService(CreateDao(helper), null!, null!, null!, null!, null!);
        var result = await service.GetSeatMapJson(new ScheduleGetSeatMapJson_RequestData { ScheduleId = 2 });
        if (json == "[]")
        {
            Assert.True(result.ResponseCode > 0);
            Assert.Empty(result.Data.Seats);
        }
        else
        {
            Assert.Equal(Lib.Utils.Enum.EResponseCode.EXCEPTION.Id, result.ResponseCode);
        }
    }

    [Fact]
    public async Task SeatMapPreservesDatabaseFailureWithoutDecodingPayload()
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetListSP<ScheduleSeatMapJsonDto>("CMS_SP_Schedule_GetSeatMap_JSON", It.IsAny<MySqlParameter[]>()))
            .Returns((string _, MySqlParameter[] pars) =>
            {
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = -1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "missing schedule";
                return new List<ScheduleSeatMapJsonDto>();
            });
        var service = new ScheduleService(CreateDao(helper), null!, null!, null!, null!, null!);
        var result = await service.GetSeatMapJson(new ScheduleGetSeatMapJson_RequestData { ScheduleId = 2 });
        Assert.Equal(Lib.Utils.Enum.EResponseCode.FAIL.Id, result.ResponseCode);
        Assert.Equal("missing schedule", result.Description);
    }

    [Fact]
    public async Task PriceReadDoesNotTurnMissingItemIdentityIntoZero()
    {
        var dao = new Mock<IScheduleDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetItemsForSaleBySchedule(It.IsAny<GetItemsForSaleByScheduleRequest>()))
            .Returns(new GetItemsForSaleByScheduleResponse { ResponseCode = 1, Items = new() { new() { ItemID = null, OriginalPrice = 300000, BasePrice = 300000, DynamicPrice = 300000.00m } } });
        var service = new ScheduleService(dao.Object, null!, null!, null!, null!, null!);
        var result = await new APIs.Admin.Controllers.ScheduleController(service).GetItemsForSaleBySchedule(new ScheduleGetItemsForSale_RequestData { ScheduleId = 2 });
        using var http = new HttpClient(new ResponseHandler(System.Text.Json.JsonSerializer.Serialize(result))) { BaseAddress = new Uri("https://test.invalid/") };
        var response = await new ScheduleClient(http).GetItemsForSaleBySchedule(new Request.ScheduleGetItemsForSale { ScheduleId = 2 });
        var item = Assert.Single(response.Data.Items);
        Assert.Null(item.ItemID);
        Assert.Equal(300000L, item.BasePrice);
        Assert.Equal(300000.00m, item.DynamicPrice);
    }

    [Theory]
    [InlineData("[]", "[]")]
    [InlineData("[2147483657]", "[2147483657]")]
    [InlineData("[\"2147483657\",\"19\"]", "[2147483657,19]")]
    public async Task LockSeatsSendsFullSnapshotAndReasonWithoutSeparateUnlock(string input, string expected)
    {
        var dao = new Mock<IScheduleDAO>(MockBehavior.Strict);
        dao.Setup(x => x.LockSeats(It.Is<LockSeatsRequest>(r => r.ScheduleId == 2
                && r.SeatIdsJson == expected && r.LockReason == "maintenance" && r.LockedBy == "admin")))
            .Returns(new ScheduleActionResponse { ResponseCode = 1 });
        var service = new ScheduleService(dao.Object, null!, null!, null!, null!, null!);
        var result = await service.LockSeats(new ScheduleLockSeats_RequestData
        {
            ScheduleId = 2, SeatIdsJson = input, LockReason = "maintenance", LockedBy = "admin"
        });
        Assert.True(result.ResponseCode > 0);
        dao.VerifyAll();
        dao.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("null")]
    [InlineData("{")]
    [InlineData("{}")]
    [InlineData("[0]")]
    [InlineData("[1,\"1\"]")]
    [InlineData("[1.5]")]
    [InlineData("[9223372036854775808]")]
    public async Task InvalidLockSnapshotNeverReachesDao(string? json)
    {
        var dao = new Mock<IScheduleDAO>(MockBehavior.Strict);
        var service = new ScheduleService(dao.Object, null!, null!, null!, null!, null!);
        var result = await service.LockSeats(new ScheduleLockSeats_RequestData { ScheduleId = 2, SeatIdsJson = json });
        Assert.Equal(Lib.Utils.Enum.EResponseCode.FAIL.Id, result.ResponseCode);
        dao.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{")]
    [InlineData("[{\"Price\":300000}]")]
    [InlineData("[{\"ItemID\":0,\"Price\":300000}]")]
    [InlineData("[{\"ItemID\":7,\"Price\":1.5}]")]
    [InlineData("[{\"ItemID\":7,\"Price\":-1}]")]
    public async Task InvalidPriceIdentityOrAmountNeverReachesDao(string json)
    {
        var dao = new Mock<IScheduleDAO>(MockBehavior.Strict);
        var service = new ScheduleService(dao.Object, null!, null!, null!, null!, null!);
        var result = await service.SetPrice(new ScheduleSetPrice_RequestData { ScheduleId = 2, PriceJson = json });
        Assert.Equal(Lib.Utils.Enum.EResponseCode.FAIL.Id, result.ResponseCode);
        dao.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ValidPriceRetainsItemIdentityAndBigintAmountAndPropagatesDbRejection()
    {
        const string prices = "[{\"ItemID\":7,\"Price\":3000000000}]";
        var dao = new Mock<IScheduleDAO>(MockBehavior.Strict);
        dao.SetupSequence(x => x.GetScheduleById(It.IsAny<GetScheduleByIdRequest>()))
            .Returns(new GetScheduleByIdResponse { ResponseCode = 1, ScheduleInfo = new ScheduleDto { ScheduleId = 2 } })
            .Returns(new GetScheduleByIdResponse { ResponseCode = -1 });
        dao.Setup(x => x.SetPrice(It.Is<SetSchedulePriceRequest>(r => r.PriceJson == prices && r.DynamicRuleIdsJson == "[]")))
            .Returns(new ScheduleActionResponse { ResponseCode = -1, ResponseMessage = "missing item mapping" });
        var service = new ScheduleService(dao.Object, null!, null!, null!, null!, null!);
        var result = await service.SetPrice(new ScheduleSetPrice_RequestData { ScheduleId = 2, PriceJson = prices, DynamicRuleIdsJson = "[]" });
        Assert.True(result.ResponseCode < 0);
        Assert.Equal("missing item mapping", result.Description);
        dao.VerifyAll();
    }

    [Fact]
    public async Task FailedCalendarAndDetailReachCmsAsFailure()
    {
        using var http = new HttpClient(new ResponseHandler("{\"ResponseCode\":-1,\"Description\":\"database failure\",\"Data\":null}")) { BaseAddress = new Uri("https://test.invalid/") };
        var client = new ScheduleClient(http);
        var cms = new ScheduleController(client, null!, null!);
        var calendar = Assert.IsType<ObjectResult>(await cms.GetCalendarEvents(null, null, "CLOSE_SALE"));
        Assert.Equal(502, calendar.StatusCode);
        Assert.Equal("database failure", Assert.IsType<DataResponsive<Response.ScheduleGetCalendar>>(calendar.Value).Description);
        var detail = Assert.IsType<ObjectResult>(await cms.ScheduleGetDetail(new Request.ScheduleGetById { ScheduleId = 2 }));
        Assert.Equal(502, detail.StatusCode);
        Assert.Equal("database failure", Assert.IsType<DataResponsive<Response.ScheduleGetById>>(detail.Value).Description);
    }

    [Fact]
    public void FailedCalendarDoesNotIndexMissingResultSets()
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetMultipleListsSP("CMS_SP_Schedule_GetCalendar", It.IsAny<MySqlParameter[]>(), It.IsAny<Type[]>()))
            .Returns((string _, MySqlParameter[] pars, Type[] _) =>
            {
                pars.Single(p => p.ParameterName == "p_ResponseCode").Value = -1;
                pars.Single(p => p.ParameterName == "p_ResponseMessage").Value = "calendar failure";
                return new List<IList>();
            });
        var result = CreateDao(helper).GetScheduleCalendar(new GetScheduleCalendarRequest { Year = 2030, Month = 1 });
        Assert.Equal(-1, result.ResponseCode);
        Assert.Equal("calendar failure", result.ResponseMessage);
    }

    [Fact]
    public async Task CmsRejectsMissingPriceIdentityBeforeApiCall()
    {
        var client = new Mock<IScheduleClient>(MockBehavior.Strict);
        var cms = new ScheduleController(client.Object, null!, null!);
        var action = Assert.IsType<JsonResult>(await cms.SaveDataScheduleStep2(new CMS.Models.SaveScheduleModel
        {
            ScheduleId = 2, ListItems = new() { new() { ItemID = 0, Price = 300000 } }
        }));
        Assert.True(Assert.IsType<DataResponsive>(action.Value).ResponseCode < 0);
        client.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SoldOutPausePreservesDatabaseRejectionWithoutOtherMutations()
    {
        var dao = new Mock<IScheduleDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetScheduleById(It.IsAny<GetScheduleByIdRequest>()))
            .Returns(new GetScheduleByIdResponse { ResponseCode = 1, ScheduleInfo = new ScheduleDto { ScheduleId = 2, Status = Model.Admin.Enums.EStatusSchedule.SOLD_OUT.Id } });
        dao.Setup(x => x.ChangeStatus(It.Is<ChangeScheduleStatusRequest>(r => r.ScheduleID == 2 && r.Status == Model.Admin.Enums.EStatusSchedule.PAUSED.Id)))
            .Returns(new ScheduleActionResponse { ResponseCode = -1, ResponseMessage = "transition rejected" });
        var service = new ScheduleService(dao.Object, null!, null!, null!, null!, null!);
        var response = await service.ChangeStatus(new ScheduleChangeStatus_RequestData { ScheduleID = 2, Status = Model.Admin.Enums.EStatusSchedule.PAUSED.Id });
        Assert.True(response.ResponseCode < 0);
        Assert.Equal("transition rejected", response.Description);
        dao.VerifyAll();
        dao.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CalendarTimestampBindsAndForwardsNonCurrentMonth()
    {
        // The calendar producer is checked against this timestamp using the page's Moment library.
        var binding = new DefaultModelBindingContext
        {
            ModelName = "date",
            ModelMetadata = new EmptyModelMetadataProvider().GetMetadataForType(typeof(DateTime?)),
            ModelState = new ModelStateDictionary(),
            ValueProvider = new QueryStringValueProvider(BindingSource.Query,
                new QueryCollection(new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>
                {
                    ["date"] = "2027-02-01T00:00:00"
                }), System.Globalization.CultureInfo.InvariantCulture)
        };
        await new DateTimeBinder().BindModelAsync(binding);
        Assert.True(binding.Result.IsModelSet);
        Assert.True(binding.ModelState.IsValid);
        var date = Assert.IsType<DateTime>(binding.Result.Model);
        Assert.Equal(new DateTime(2027, 2, 1), date);

        var client = new Mock<IScheduleClient>(MockBehavior.Strict);
        client.Setup(x => x.GetScheduleCalendar(It.Is<Request.ScheduleGetCalendar>(r => r.Year == 2027 && r.Month == 2)))
            .ReturnsAsync(new DataResponsive<Response.ScheduleGetCalendar>().returnData(new Response.ScheduleGetCalendar(), Lib.Utils.Enum.EResponseCode.SUCCESS));
        var cms = new ScheduleController(client.Object, null!, null!);
        Assert.IsType<JsonResult>(await cms.GetCalendarEvents(date, null, ""));
        client.VerifyAll();
    }

    private sealed class ResponseHandler : HttpMessageHandler
    {
        private readonly string responseJson;

        public ResponseHandler(string responseJson)
        {
            this.responseJson = responseJson;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseJson)
            });
        }
    }
}
