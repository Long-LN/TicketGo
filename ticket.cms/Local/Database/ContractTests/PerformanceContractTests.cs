extern alias PublicDtos;
using System.Collections;
using System.Data;
using System.Text.RegularExpressions;
using DataAccess.Ticket.DTO;
using MySqlConnector;
using MySQLHelpers;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using HomePageLocationDropdownDto = PublicDtos::DataAccess.Ticket.DTO.HomePageLocationDropdownDto;
using HomePageShowCategoryDto = PublicDtos::DataAccess.Ticket.DTO.HomePageShowCategoryDto;
using HomePageShowDto = PublicDtos::DataAccess.Ticket.DTO.HomePageShowDto;
using HomePageUpcomingShowDto = PublicDtos::DataAccess.Ticket.DTO.HomePageUpcomingShowDto;
using HomePageShowDropdownDto = PublicDtos::DataAccess.Ticket.DTO.HomePageShowDropdownDto;
using HomePageShowDetailDto = PublicDtos::DataAccess.Ticket.DTO.HomePageShowDetailDto;
using HomePageShowVenueDto = PublicDtos::DataAccess.Ticket.DTO.HomePageShowVenueDto;
using HomePageScheduleCalendarDto1 = PublicDtos::DataAccess.Ticket.DTO.HomePageScheduleCalendarDto1;
using HomePageScheduleCalendarDto2 = PublicDtos::DataAccess.Ticket.DTO.HomePageScheduleCalendarDto2;
using HomePageShowActiveDto = PublicDtos::DataAccess.Ticket.DTO.HomePageShowActiveDto;
using HomePageVenueDropdownDto = PublicDtos::DataAccess.Ticket.DTO.HomePageVenueDropdownDto;
using LocationCountryDto = PublicDtos::DataAccess.Ticket.DTO.LocationCountryDto;
using LocationProvinceDto = PublicDtos::DataAccess.Ticket.DTO.LocationProvinceDto;
using LocationWardDto = PublicDtos::DataAccess.Ticket.DTO.LocationWardDto;
using PublicScheduleDetailDto = PublicDtos::DataAccess.Ticket.DTO.ScheduleDetailResultDto;

internal static class PerformanceContractTests
{
    private static readonly Dictionary<string, JObject> Contracts = JObject.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "p2-contracts.json")))["procedures"]!
        .Cast<JObject>().ToDictionary(item => item.Value<string>("sp")!, StringComparer.Ordinal);
    private static readonly HashSet<string> Called = new(StringComparer.Ordinal);
    private static string connectionString = string.Empty;
    private static int assertions;

    private sealed record Result(MySqlParameter[] Parameters, List<IList> Sets)
    {
        public int Code => Parameters.Any(p => p.ParameterName.Equals("p_ResponseCode", StringComparison.OrdinalIgnoreCase)) ? Convert.ToInt32(Parameters.Single(p => p.ParameterName.Equals("p_ResponseCode", StringComparison.OrdinalIgnoreCase)).Value) : 1;
        public long Number(string name)
        {
            return Convert.ToInt64(Parameters.Single(p => p.ParameterName.Equals(name, StringComparison.OrdinalIgnoreCase)).Value);
        }
    }

    private static void Require(bool value, string message)
    {
        if (!value)
        {
            throw new InvalidOperationException(message);
        }
        Interlocked.Increment(ref assertions);
    }

    private static Dictionary<string, object?> Values(params (string Name, object? Value)[] changes)
    {
        var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["p_PageIndex"] = 1, ["p_PageSize"] = 100, ["p_Status"] = "ALL", ["p_ShowId"] = 1,
            ["p_HallId"] = 1, ["p_VenueId"] = 1, ["p_Year"] = DateTime.Today.Year, ["p_Month"] = DateTime.Today.Month,
            ["p_CountryID"] = 1, ["p_ProvinceID"] = 1, ["p_ReturnResultSet"] = 1, ["p_Limit"] = 20,
            ["p_CreatedBy"] = "local-contract", ["p_UpdatedBy"] = "local-contract", ["p_ModifiedBy"] = "local-contract", ["p_DeletedBy"] = "local-contract",
            ["p_LockedBy"] = "local-contract", ["p_UnlockedBy"] = "local-contract"
        };
        foreach (var change in changes)
        {
            values[change.Name] = change.Value;
        }
        return values;
    }

    private static Result Call(string name, Dictionary<string, object?> values, params Type[] types)
    {
        var parameters = Contracts[name]["parameters"]!.Cast<JObject>().Select(spec =>
        {
            var sql = spec.Value<string>("sql_type")!;
            var parameter = spec.Value<string>("name")!;
            var provider = sql.Split('(')[0] switch
            {
                "INT" => MySqlDbType.Int32, "BIGINT" => MySqlDbType.Int64, "TINYINT" => MySqlDbType.Byte,
                "DATE" => MySqlDbType.Date, "DATETIME" => MySqlDbType.DateTime,
                "LONGTEXT" => MySqlDbType.LongText, "MEDIUMTEXT" => MySqlDbType.MediumText, _ => MySqlDbType.VarChar
            };
            var length = Regex.Match(sql, @"\((\d+)\)");
            return new MySqlParameter(parameter, provider)
            {
                Direction = spec.Value<string>("direction") == "OUT" ? ParameterDirection.Output : ParameterDirection.Input,
                Value = values.GetValueOrDefault(parameter) ?? DBNull.Value,
                Size = provider == MySqlDbType.VarChar && length.Success ? int.Parse(length.Groups[1].Value) : 0
            };
        }).ToArray();
        var helper = new MySQLHelper(connectionString);
        List<IList> sets = [];
        if (types.Length == 0)
        {
            helper.ExecuteNonQuerySP(name, parameters);
        }
        else
        {
            sets = helper.GetMultipleListsSP(name, types, parameters);
        }
        lock (Called)
        {
            Called.Add(name);
        }
        return new Result(parameters, sets);
    }

    public static void Run(string adminConnection)
    {
        connectionString = new MySqlConnectionStringBuilder(adminConnection) { Database = "ticket_local" }.ConnectionString;
        var token = "P2_" + Guid.NewGuid().ToString("N");
        var venue = Call("CMS_SP_Venue_Save", Values(("p_VenueId", 0), ("p_VenueName", token), ("p_VenueAddr", "Địa chỉ giả local"), ("p_Status", "ACTIVE")));
        Require(venue.Code == 1, "Create a synthetic venue.");
        var venueID = (int)venue.Number("p_NewVenueID");
        Require(Call("CMS_SP_Venue_Save", Values(("p_VenueId", 0), ("p_VenueName", token), ("p_VenueAddr", "local"), ("p_Status", "ACTIVE"))).Code < 0, "Duplicate venue rejected.");
        var venues = Call("CMS_SP_Venue_GetList", Values(("p_Keyword", token)), typeof(VenueDto));
        Require(venues.Code == 1 && venues.Number("p_TotalRecords") == 1 && ((VenueDto)venues.Sets[0][0]!).VenueID == venueID, "Venue DTO and total match.");
        Require(Call("CMS_SP_Venue_GetById", Values(("p_VenueID", venueID)), typeof(VenueDto), typeof(VenueHallDto)).Sets.Count == 2, "Venue returns two result sets.");
        Require(Call("CMS_SP_Venue_GetDropdown", Values(), typeof(VenueDto)).Sets[0].Cast<VenueDto>().Any(v => v.VenueID == venueID), "Active venue dropdown.");
        Require(Call("CMS_SP_Venue_ChangeStatus", Values(("p_VenueID", venueID), ("p_NewStatus", "INACTIVE"))).Code == 1, "Change venue status.");
        Require(!Call("CMS_SP_Venue_GetDropdown", Values(), typeof(VenueDto)).Sets[0].Cast<VenueDto>().Any(v => v.VenueID == venueID), "Inactive venue hidden.");
        Call("CMS_SP_Venue_ChangeStatus", Values(("p_VenueID", venueID), ("p_NewStatus", "ACTIVE")));
        var typeJson = JsonConvert.SerializeObject(new[] { new { SeatTypeName = "Thường", DefaultPrice = 150000, Color = "#0080FF", SortOrder = 1 }, new { SeatTypeName = "VIP", DefaultPrice = 250000, Color = "#E50914", SortOrder = 2 } });
        var hallValues = Values(("p_HallId", 0), ("p_VenueId", venueID), ("p_HallName", token), ("p_Capacity", 20), ("p_Scale", "20 ghế"), ("p_Status", "UNUSED"), ("p_SeatTypesJson", typeJson));
        var hall = Call("CMS_SP_Hall_Save_Wizard", hallValues);
        Require(hall.Code == 1, "Wizard saves hall and seat types atomically; response code " + hall.Code);
        var hallID = (int)hall.Number("p_NewHallId");
        Require(Call("CMS_SP_Venue_Delete", Values(("p_VenueId", venueID))).Code < 0, "Venue cannot delete existing halls.");
        var types = Call("CMS_SP_HallSeatType_GetByHall", Values(("p_HallId", hallID)), typeof(HallSeatType)).Sets[0].Cast<HallSeatType>().ToList();
        Require(types.Count == 2 && types.All(t => t.ItemID > 0), "Wizard creates real SKU items for both seat types.");
        var seats = Enumerable.Range(1, 4).Select(i => new { Row = "A", Positon = i.ToString(), HallSeatTypeId = types[i < 3 ? 0 : 1].HallSeatTypeId, Pos_X = i * 30, Pos_Y = 20, Width = 20, Height = 20 }).ToArray();
        var seatValues = Values(("p_HallId", hallID), ("p_SeatsJson", JsonConvert.SerializeObject(seats)), ("p_Mode", "PREVIEW"));
        Require(Call("CMS_SP_Hall_ImportSeatMap", seatValues, typeof(SeatMapView), typeof(SeatMapView)).Code == 1, "Preview parses seat map.");
        Require(Call("CMS_SP_Hall_GetSeatMap", Values(("p_HallId", hallID)), typeof(SeatMapView)).Sets[0].Count == 0, "Preview does not persist seats.");
        seatValues["p_Mode"] = "SAVE";
        Require(Call("CMS_SP_Hall_ImportSeatMap", seatValues).Code == 1, "Persist the seat map.");
        var map = Call("CMS_SP_Hall_GetSeatMap", Values(("p_HallId", hallID)), typeof(SeatMapView)).Sets[0].Cast<SeatMapView>().ToList();
        Require(map.Count == 4 && map.Select(s => s.SeatName).Distinct().Count() == 4, "Seat rows preserve names, types and positions.");
        seatValues["p_SeatsJson"] = JsonConvert.SerializeObject(new[] { seats[0], seats[0] });
        Require(Call("CMS_SP_Hall_ImportSeatMap", seatValues).Code < 0, "Duplicate import rolls back.");
        Require(Call("CMS_SP_Hall_GetSeatMap", Values(("p_HallId", hallID)), typeof(SeatMapView)).Sets[0].Count == 4, "Failed import preserves map.");
        var coords = JsonConvert.SerializeObject(map.Select(m => new { Name = m.SeatName, X = 50, Y = 60, Width = 22, Height = 23 }));
        Require(Call("CMS_SP_Hall_UpdateSeatCoordinates", Values(("p_HallId", hallID), ("p_CoordinatesJson", coords))).Code == 1, "Canvas Name/X/Y payload accepted.");
        Require(((SeatMapView)Call("CMS_SP_Hall_GetSeatMap", Values(("p_HallId", hallID)), typeof(SeatMapView)).Sets[0][0]!).Pos_X == 50, "Coordinates actually persist.");
        hallValues["p_HallId"] = hallID; hallValues["p_SeatTypesJson"] = "[]";
        Require(Call("CMS_SP_Hall_Save_Wizard", hallValues).Code == -6, "Cannot remove a seat type referenced by seats.");
        Require(Call("CMS_SP_Hall_Update", Values(("p_HallId", hallID), ("p_HallName", token + " edited"))).Code == 1, "Update unused hall metadata without dropping seat types.");
        Require(Call("CMS_SP_Hall_GetById", Values(("p_HallId", hallID)), typeof(HallManageDetail)).Sets[0].Count == 1, "Hall detail DTO including JSON.");
        Require(Call("CMS_SP_Hall_GetList", Values(("p_VenueId", venueID)), typeof(HallManage)).Number("p_TotalRecords") == 1, "Hall paging/filter total.");
        Require(Call("CMS_SP_Hall_GetList", Values(("p_VenueId", venueID), ("p_PageSize", int.MaxValue), ("p_Status", "CHUA_SD")), typeof(HallManage)).Number("p_TotalRecords") == 1, "CMS schedule hall selector accepts legacy status and int.MaxValue paging.");
        Require(Call("CMS_SP_Hall_ChangeStatus", Values(("p_HallId", hallID), ("p_Action", "CLOSE"))).Code == 1, "Close unused hall.");
        Require(Call("CMS_SP_Hall_ChangeStatus", Values(("p_HallId", hallID), ("p_Action", "OPEN"))).Code == 1, "Reopen unused hall.");
        var extra = Call("CMS_SP_Hall_Insert", Values(("p_VenueId", venueID), ("p_HallName", token + " extra"), ("p_SeatTypesJson", typeJson)));
        Require(extra.Code == 1 && Call("CMS_SP_Hall_Delete", Values(("p_HallId", extra.Number("p_NewHallId")))).Code == 1, "Legacy insert/delete paths.");
        var badHall = Call("CMS_SP_Hall_Save_Wizard", Values(("p_HallId", 0), ("p_VenueId", venueID), ("p_HallName", token + " rollback"), ("p_Status", "UNUSED"), ("p_SeatTypesJson", "[{\"SeatTypeName\":\"Bad\",\"DefaultPrice\":-1,\"Color\":\"#000000\"}]")));
        Require(badHall.Code == -8, "Invalid type price rejects entire wizard.");
        Require(Call("CMS_SP_Hall_GetList", Values(("p_VenueId", venueID), ("p_Keyword", token + " rollback")), typeof(HallManage)).Number("p_TotalRecords") == 0, "Wizard metadata rollback is atomic.");

        var showValues = Values(("p_ShowCode", token), ("p_ShowName", token), ("p_Status", "DRAFT"), ("p_CategoryIdsJson", "[1]"), ("p_GalleryUrlsJson", "[]"));
        var show = Call("CMS_SP_Show_Insert", showValues);
        Require(show.Code == 1, "Create draft show.");
        var showID = (int)show.Number("p_NewShowId");
        showValues["p_ShowId"] = showID;
        Require(Call("CMS_SP_Show_Update", showValues).Code == 1, "Update show metadata and categories.");
        var detail = Call("CMS_SP_Show_GetById", Values(("p_ShowId", showID)), typeof(ShowDto));
        Require(detail.Sets[0].Count == 1, "Show detail maps actual DTO.");
        var categoryDetails = JsonConvert.DeserializeObject<List<ShowCategoryDto>>(((ShowDto)detail.Sets[0][0]!).CategoryIdsJson);
        Require(categoryDetails?.Single().CategoryID == 1, "Show category JSON matches service deserialization.");
        Require(Call("CMS_SP_Show_GetList", Values(("p_Keyword", token), ("p_HallId", null)), typeof(ShowGenaralDto)).Number("p_TotalRecords") == 1, "Show list/total.");
        Require(Call("CMS_SP_Show_GetCategories", Values(("p_ShowId", showID)), typeof(ShowCategoryDto)).Sets[0].Count == 1, "Full workbook show category signature.");
        foreach (var operation in new[] { "Assign", "Remove", "Replace" })
        {
            Require(Call("CMS_SP_Show_" + operation + "Categories", Values(("p_ShowId", showID), ("p_CategoryIdsJson", "[2]"))).Code == 1, "Category operation " + operation);
        }
        Require(Call("CMS_SP_Category_GetList", Values(), typeof(CategoryDTO.Response)).Sets[0].Count >= 2, "Show category catalogue.");
        Require(Call("CMS_SP_Show_ChangeStatus", Values(("p_ShowId", showID), ("p_Status", "READY"))).Code == 1, "Draft becomes ready.");
        Require(Call("CMS_SP_Show_ChangeStatus", Values(("p_ShowId", showID), ("p_Status", "DRAFT"))).Code < 0, "Ready cannot regress to draft.");
        var start = DateTime.Today.AddDays(90).AddHours(19);
        var scheduleValues = Values(("p_ShowId", showID), ("p_HallId", hallID), ("p_StartTime", start), ("p_EndTime", start.AddHours(2)), ("p_Duration", 120), ("p_OpenSaleTime", DateTime.Now.AddDays(-1)), ("p_CloseSaleTime", start), ("p_CheckInTime", start.AddHours(-1)), ("p_CheckInEndTime", start.AddHours(1)));
        var schedule = Call("CMS_SP_Schedule_Insert", scheduleValues);
        Require(schedule.Code == 1, "Create schedule with valid windows and real seats.");
        var scheduleID = (int)schedule.Number("p_NewScheduleId");
        scheduleValues["p_ScheduleId"] = scheduleID;
        var detailTypes = new[] { typeof(ScheduleDto), typeof(SeatPriceDto), typeof(DynamicRuleDto), typeof(ActionLogDto), typeof(ScheduleLockedSeatDto) };
        var scheduleDetail = Call("CMS_SP_Schedule_GetById", Values(("p_ScheduleId", scheduleID)), detailTypes);
        Require(scheduleDetail.Sets.Count == 5 && ((ScheduleDto)scheduleDetail.Sets[0][0]!).TotalSeats == 4 && scheduleDetail.Sets[1].Count == 2, "Schedule detail returns five typed result sets.");
        Require(Call("CMS_SP_Schedule_Insert", scheduleValues).Code == -409, "Overlap in same hall rejected.");
        var invalidWindow = new Dictionary<string, object?>(scheduleValues, StringComparer.OrdinalIgnoreCase) { ["p_OpenSaleTime"] = start.AddHours(1) };
        Require(Call("CMS_SP_Schedule_Insert", invalidWindow).Code < 0, "Invalid sale window cannot create a schedule.");
        var concurrentValues = new Dictionary<string, object?>(scheduleValues, StringComparer.OrdinalIgnoreCase)
        {
            ["p_StartTime"] = start.AddDays(1), ["p_EndTime"] = start.AddDays(1).AddHours(2),
            ["p_CloseSaleTime"] = start.AddDays(1), ["p_CheckInTime"] = start.AddDays(1).AddHours(-1), ["p_CheckInEndTime"] = start.AddDays(1).AddHours(1)
        };
        var race = Enumerable.Range(0, 2).Select(_ => Task.Run(() => Call("CMS_SP_Schedule_Insert", concurrentValues))).ToArray();
        Task.WaitAll(race);
        Require(race.Count(t => t.Result.Code == 1) == 1 && race.Count(t => t.Result.Code == -409) == 1, "Concurrent overlap permits exactly one schedule.");
        Require(Call("CMS_SP_Schedule_Delete", Values(("p_ScheduleId", race.Single(t => t.Result.Code == 1).Result.Number("p_NewScheduleId")))).Code == 1, "Remove the concurrent synthetic fixture.");
        Require(Call("CMS_SP_Schedule_Update", scheduleValues).Code == 1, "Update ready schedule.");
        var calendar = Call("CMS_SP_Schedule_GetCalendar", Values(("p_Year", start.Year), ("p_Month", start.Month), ("p_ShowId", showID), ("p_HallId", hallID)), typeof(ScheduleCalendarDailyDto), typeof(ScheduleCalendarFlatDto));
        Require(calendar.Sets.Count == 2 && calendar.Sets[1].Count == 1, "Calendar returns summary and detail sets.");
        Require(Call("CMS_SP_Schedule_GetList", Values(("p_ShowId", showID), ("p_HallId", hallID)), typeof(ScheduleDto)).Number("p_TotalRecords") == 1, "Schedule paging filters.");
        var mapResult = Call("CMS_SP_Schedule_GetSeatMap_JSON", Values(("p_ScheduleId", scheduleID)), typeof(ScheduleSeatMapJsonDto));
        var mappedSeats = JsonConvert.DeserializeObject<List<SeatMapDto>>(((ScheduleSeatMapJsonDto)mapResult.Sets[0][0]!).SeatMapJson)!;
        Require(mappedSeats.Count == 4 && mappedSeats.All(s => s.CurrentPrice > 0), "Seat JSON maps actual DTO and snapshot prices.");
        var firstSeat = mappedSeats[0].ShowSeatID;
        Require(Call("CMS_SP_Schedule_LockSeats", Values(("p_ScheduleId", scheduleID), ("p_SeatIdsJson", "[" + firstSeat + "]"), ("p_LockReason", "thử nghiệm"))).Code == 1, "Administrative lock.");
        var locked = (ScheduleDto)Call("CMS_SP_Schedule_GetById", Values(("p_ScheduleId", scheduleID)), detailTypes).Sets[0][0]!;
        Require(locked.BlockedSeats == 1 && locked.SoldSeats == 0 && locked.AvailableSeats == 3, "Blocked seats are not counted as sold.");
        Require(Call("CMS_SP_Schedule_LockSeats", Values(("p_ScheduleId", scheduleID), ("p_SeatIdsJson", "[" + firstSeat + ",999999999]"))).Code < 0, "Invalid lock batch rejects atomically.");
        Require(Call("CMS_SP_Schedule_UnlockSeats", Values(("p_ScheduleId", scheduleID), ("p_SeatIdsJson", "[" + firstSeat + "]"))).Code == 1, "Unlock supports source-only contract.");
        var item = (SeatPriceDto)scheduleDetail.Sets[1][0]!;
        Require(Call("CMS_SP_Schedule_SetPrice", Values(("p_ScheduleId", scheduleID), ("p_PriceJson", "[{\"ItemID\":" + item.ItemID + ",\"Price\":170000}]"), ("p_DynamicRuleIdsJson", "[]"))).Code == 1, "Base-price patch.");
        Require(Call("CMS_SP_Schedule_GetPriceHistory", Values(("p_ScheduleId", scheduleID)), typeof(PriceHistoryDto)).Sets[0].Count == 1, "Real price history persisted.");
        Require(Call("CMS_SP_Schedule_SetPrice", Values(("p_ScheduleId", scheduleID), ("p_PriceJson", "[{\"ItemID\":" + item.ItemID + ",\"Price\":180000},{\"ItemID\":999999,\"Price\":100000}]"))).Code < 0, "Invalid item rolls back price batch.");
        var pricesAfterFailure = Call("CMS_SP_Schedule_GetById", Values(("p_ScheduleId", scheduleID)), detailTypes).Sets[1].Cast<SeatPriceDto>();
        Require(pricesAfterFailure.Single(p => p.ItemID == item.ItemID).Price == 170000, "Failed price batch preserves previous price.");
        Require(Call("CMS_SP_Schedule_Update", scheduleValues).Code == 1, "A metadata update preserves the existing price snapshot.");
        var pricesAfterUpdate = Call("CMS_SP_Schedule_GetById", Values(("p_ScheduleId", scheduleID)), detailTypes).Sets[1].Cast<SeatPriceDto>();
        Require(pricesAfterUpdate.Single(p => p.ItemID == item.ItemID).Price == 170000, "Updating time/notes does not reset configured prices.");
        var lockRace = Enumerable.Range(0, 2).Select(_ => Task.Run(() => Call("CMS_SP_Schedule_LockSeats", Values(("p_ScheduleId", scheduleID), ("p_SeatIdsJson", "[" + firstSeat + "]"))))).ToArray();
        Task.WaitAll(lockRace);
        Require(lockRace.Count(t => t.Result.Code == 1) == 1 && lockRace.Count(t => t.Result.Code < 0) == 1, "Concurrent administrative lock has one winner.");
        Require(Call("CMS_SP_Schedule_UnlockSeats", Values(("p_ScheduleId", scheduleID), ("p_SeatIdsJson", "[" + firstSeat + "]"))).Code == 1, "Restore the concurrent lock fixture.");
        Require(Call("CMS_SP_Schedule_ChangeStatus", Values(("p_ScheduleId", scheduleID), ("p_Status", "CANCELED"))).Code < 0, "Cancellation/refund cannot run in local.");
        Require(Call("CMS_SP_Schedule_ChangeStatus", Values(("p_ScheduleId", scheduleID), ("p_Status", "RUNNING"))).Code < 0, "Cannot mark a future schedule as running.");
        Require(Call("CMS_SP_Schedule_ChangeStatus", Values(("p_ScheduleId", scheduleID), ("p_Status", "ENDED"))).Code < 0, "Cannot finish a future schedule early.");
        Require(Call("CMS_SP_Hall_Delete", Values(("p_HallId", hallID))).Code < 0 && Call("CMS_SP_Show_Delete", Values(("p_ShowId", showID))).Code < 0, "Used resources cannot be deleted.");
        Require(Call("CMS_SP_Hall_UpdateSeatCoordinates", Values(("p_HallId", hallID), ("p_CoordinatesJson", coords))).Code < 0, "Used map coordinates cannot change.");
        Require(Call("CMS_SP_Schedule_Delete", Values(("p_ScheduleId", scheduleID))).Code == 1, "Unused ready schedule soft deletion.");
        Require(Call("CMS_SP_Show_ChangeStatus", Values(("p_ShowId", showID), ("p_Status", "CLOSED"))).Code == 1, "Close show after removing active schedule.");
        Require(Call("CMS_SP_Schedule_AutoUpdateStatus", Values()).Code == 1, "Explicit local status refresh.");

        PublicReads();
        var signatureRows = new MySQLHelper(connectionString).GetDataTable("SELECT SPECIFIC_NAME,PARAMETER_NAME,PARAMETER_MODE,DTD_IDENTIFIER FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' ORDER BY SPECIFIC_NAME,ORDINAL_POSITION");
        foreach (var contract in Contracts)
        {
            var rows = signatureRows.AsEnumerable().Where(row => row.Field<string>("SPECIFIC_NAME") == contract.Key).ToList();
            var expected = contract.Value["parameters"]!.Cast<JObject>().ToList();
            Require(rows.Count == expected.Count, "Signature arity " + contract.Key);
            for (var index = 0; index < rows.Count; index++)
            {
                Require(rows[index].Field<string>("PARAMETER_NAME") == expected[index].Value<string>("name") && rows[index].Field<string>("PARAMETER_MODE") == expected[index].Value<string>("direction"), "Parameter name/direction " + contract.Key);
            }
        }
        Require(Called.SetEquals(Contracts.Keys), "Every implemented P2 procedure was called.");
        Console.WriteLine(JsonConvert.SerializeObject(new { Result = "PASS", Phase = "P2", Assertions = assertions, Procedures = Called.Count, ActualDtosAndHelper = true, RemoteConnections = 0 }));
    }

    private static void PublicReads()
    {
        Require(((LocationCountryDto)Call("SP_Location_GetCountries", Values(), typeof(LocationCountryDto)).Sets[0][0]!).CountryID == 1, "Local country DTO and ID.");
        Require(((LocationProvinceDto)Call("SP_Location_GetProvinces", Values(), typeof(LocationProvinceDto)).Sets[0][0]!).ProvinceID == 1, "Local province DTO and ID.");
        Require(((LocationWardDto)Call("SP_Location_GetWards", Values(), typeof(LocationWardDto)).Sets[0][0]!).WardID == 1, "Local ward DTO and ID.");
        Require(Call("SP_ShowCategory_GetList", Values(), typeof(HomePageShowCategoryDto)).Sets[0].Count >= 2, "Public show categories.");
        var home = Call("SP_B2C_GetHomeShows", Values(), typeof(HomePageShowDto)).Sets[0].Cast<HomePageShowDto>().ToList();
        Require(home.Any(s => s.ShowID == 1) && home.All(s => s.ShowID != 2), "Public discovery includes READY and excludes DRAFT.");
        Require(Call("SP_Show_GetUpcoming", Values(), typeof(HomePageUpcomingShowDto)).Sets[0].Count > 0, "Upcoming shows have real schedules.");
        Require(Call("SP_Show_GetListForDropdown", Values(), typeof(HomePageShowDropdownDto)).Sets[0].Count > 0, "Show dropdown.");
        Require(Call("SP_ShowSchedule_GetListForDropdown", Values(), typeof(ScheduleDto)).Sets[0].Count > 0, "Schedule dropdown uses full canonical signature.");
        var show = Call("SP_B2C_GetShowDetail", Values(), typeof(HomePageShowDetailDto), typeof(HomePageShowVenueDto));
        Require(show.Sets.Count == 2 && show.Sets[0].Count == 1 && show.Sets[1].Count > 0, "Public show detail and venue result sets.");
        Require(Call("SP_B2C_GetShowSchedules", Values(), typeof(ScheduleDto)).Sets[0].Count > 0, "Public show schedules.");
        Require(Call("SP_B2C_GetScheduleCalendar", Values(), typeof(HomePageScheduleCalendarDto1), typeof(HomePageScheduleCalendarDto2)).Sets.Count == 2, "Public calendar result order.");
        Require(Call("SP_Show_GetList_Active", Values(), typeof(HomePageShowActiveDto)).Number("p_TotalRecords") > 0, "Active show pagination.");
        Require(Call("SP_B2C_Location_GetDropdown", Values(), typeof(HomePageLocationDropdownDto)).Number("p_TotalRecords") > 0, "Public local location dropdown.");
        Require(Call("SP_B2C_Venue_GetDropdown", Values(), typeof(HomePageVenueDropdownDto)).Number("p_TotalRecords") > 0, "Public local venue dropdown.");
        Require(((PublicScheduleDetailDto)Call("SP_GetScheduleDetail", Values(("p_ScheduleId", 1)), typeof(PublicScheduleDetailDto)).Sets[0][0]!).Capacity == 20, "Public schedule detail capacity maps the actual caller DTO.");
        Require(Call("SP_GetScheduleDetailForSale", Values(("p_ScheduleId", 1)), typeof(ScheduleDto)).Sets[0].Count == 1, "Schedule display without checkout.");
        Require(Call("SP_GetShowSeatMap_JSON", Values(("p_ScheduleId", 1), ("p_IsJson", 0)), typeof(SeatMapDto)).Sets[0].Count == 20, "Public seat map rows.");
        Require(Call("SP_GetShowSeatMap_JSON", Values(("p_ScheduleId", 1), ("p_IsJson", 1)), typeof(ScheduleSeatMapJsonDto)).Sets[0].Count == 1, "Public seat map JSON.");
        Require(Call("SP_GetItemsForSaleBySchedule", Values(("p_ScheduleId", 1)), typeof(ItemForSaleDto)).Sets[0].Count == 2, "Display base prices without payment.");
        var items = Call("SP_Item_GetListALL", Values(), typeof(ItemDto));
        Require(items.Number("p_TotalRecords") >= 4, "Actual seat SKU catalogue.");
        Require(items.Sets[0].Cast<ItemDto>().All(item => item.ItemTypeId == 1 && item.DefaultPrice > 0), "Item DTO includes real type and default price.");
    }
}
