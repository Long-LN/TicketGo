using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using Lib.Utils.Extentions;
using MySqlConnector;
using Newtonsoft.Json;
using System.Data;

namespace DataAccess.Ticket.DAOImpl;

public class PartnerOrderDAOImpl: IPartnerOrderDAO
{

    private readonly IMySQLHelper dBHelper;

    public PartnerOrderDAOImpl(IMySQLHelperFactory dBHelperFactory)
    {
        this.dBHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
    }
    #region BuyTicket

    public GetHomeShowsResultResponse GetHomeShowsResult(int PartnerID, int Limit)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_PartnerID", PartnerID)
            .AddInput("p_Limit", Limit)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();
        var result = dBHelper.GetListSP<HomeShowsResultDto>(
            "SP_B2B_GetHomeShows",
            pars
        );
        var responseCode = pars.GetValue<int>("p_ResponseCode");
        var responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
        return new GetHomeShowsResultResponse
        {
            Shows = result ?? new List<HomeShowsResultDto>(),
            ResponseCode = responseCode,
            ResponseMessage = responseMessage
        };
    }

    public GetUpcomingShowsResultResponse GetUpcomingShowsResult(int Limit)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_Limit", Limit)
            //.AddOutput("p_ResponseCode", MySqlDbType.Int32)
            //.AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();
        var result = dBHelper.GetListSP<UpcomingShowsResultDto>(
            "SP_Show_GetUpcoming",
            pars
        );
        var responseCode = pars.GetValue<int>("p_ResponseCode");
        var responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
        return new GetUpcomingShowsResultResponse
        {
            Shows = result ?? new List<UpcomingShowsResultDto>(),
            //ResponseCode = responseCode,
            //ResponseMessage = responseMessage
        };
    }
    public ShowScheduleDetailModel GetShowSchedules(int showId)
    {
        var cmd = new MySqlCommand("SP_B2C_GetShowSchedules");
        cmd.CommandType = CommandType.StoredProcedure;

        cmd.Parameters.AddWithValue("p_ShowID", showId);

        var pCode = new MySqlParameter("p_ResponseCode", MySqlDbType.Int32)
        {
            Direction = ParameterDirection.Output
        };

        var pMsg = new MySqlParameter("p_ResponseMessage", MySqlDbType.VarChar, 255)
        {
            Direction = ParameterDirection.Output
        };

        cmd.Parameters.Add(pCode);
        cmd.Parameters.Add(pMsg);

        var show = dBHelper.GetInstance<ShowScheduleDetailModel>(cmd);

        if (Convert.ToInt32(pCode.Value) <= 0)
            throw new Exception(pMsg.Value.ToString());

        ParseJson(show);

        return show;
    }
    public GetScheduleDetailResultResponse GetScheduleDetailForSaleResult(int ScheduleID)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_ScheduleID", ScheduleID)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();
        var result = dBHelper.GetInstanceSP<ScheduleDetailResultDto>(
            "SP_GetScheduleDetail",
            pars
        );
        var responseCode = pars.GetValue<int>("p_ResponseCode");
        var responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
        return new GetScheduleDetailResultResponse
        {
            ScheduleDetail = result,
            ResponseCode = responseCode,
            ResponseMessage = responseMessage
        };
    }
    public GetShowSeatMapResponse GetShowSeatMap(int scheduleId)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_IsJson", 0)
            .AddInput("p_ScheduleId", scheduleId)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
            .AddOutput("p_BackgroundImageUrl", MySqlDbType.VarChar, 2048)
            .Build();

        var result = dBHelper.GetListSP<ShowSeatMapDto>(
            "SP_GetShowSeatMap_JSON",
            pars
        );

        var responseCode = pars.GetValue<int>("p_ResponseCode");
        var responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return new GetShowSeatMapResponse
        {
            Seats = result ?? new List<ShowSeatMapDto>(),
            BackgroundImageUrl = pars.GetValue<string>("p_BackgroundImageUrl") ?? "",
            ResponseCode = responseCode,
            ResponseMessage = responseMessage
        };
    }
    public CalculateCartDiscountResponse CalculateCartDiscount(int partnerId, List<CalculateCartSeatRequest> seats)
    {
        var seatJson = JsonConvert.SerializeObject(seats);

        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_PartnerID", partnerId)
            .AddInput("p_SeatJson", seatJson)
            .AddOutput("p_TotalDiscount", MySqlDbType.Int64)
            .AddOutput("p_CalculatedSeatJson", MySqlDbType.VarChar, -1)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
            .Build();

        dBHelper.ExecuteNonQuerySP(
            "SP_B2B_CalculateCartDiscount",
            pars
        );

        var totalDiscount = pars.GetValue<long>("p_TotalDiscount");
        var calculatedJson = pars.GetValue<string>("p_CalculatedSeatJson") ?? "";

        var seatsResult = string.IsNullOrEmpty(calculatedJson)
            ? new List<CalculatedSeatDiscountDto>()
            : JsonConvert.DeserializeObject<List<CalculatedSeatDiscountDto>>(calculatedJson);

        return new CalculateCartDiscountResponse
        {
            TotalDiscount = totalDiscount,
            CalculatedSeatJson = calculatedJson,
            Seats = seatsResult,
            ResponseCode = pars.GetValue<int>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
        };
    }
    public GetDebtLimitResponse GetCurrentDebtLimit(int partnerId)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_PartnerID", partnerId)
            .AddOutput("p_LimitAmount", MySqlDbType.Int64)
            .AddOutput("p_LimitID", MySqlDbType.Int32)
            .Build();

        dBHelper.ExecuteNonQuerySP(
            "SP_DebtLimit_GetCurrent",
            pars
        );

        var limitAmount = pars.GetValue<long>("p_LimitAmount");

        int? limitId = null;
        var rawLimitId = pars.GetValue<object>("p_LimitID");
        if (rawLimitId != null && rawLimitId != DBNull.Value)
        {
            limitId = Convert.ToInt32(rawLimitId);
        }

        return new GetDebtLimitResponse
        {
            LimitAmount = limitAmount,
            LimitID = limitId
        };
    }
    public CreateOrderResponse CreateAndCheckout(CreateOrderRequest request)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_ScheduleId", request.ScheduleId)
            .AddInput("p_CustomerID", request.CustomerID)
            .AddInput("p_PartnerId", request.PartnerID)
            .AddInput("p_SeatJson", request.SeatJson)
            .AddInput("p_ItemJson", request.ItemJson)
            .AddInput("p_TotalAmount", request.TotalAmount)
            .AddInput("p_BookingType", request.BookingType)
            .AddInput("p_PaymentMethod", request.PaymentMethod)
            .AddInput("p_VoucherCode", request.VoucherCode)
            .AddInput("p_IsB2BHold", request.IsB2BHold)
            .AddInput("p_PartnerNote", request.PartnerNote)
            .AddInput("p_BuyerName", request.BuyerName)
            .AddInput("p_BuyerPhone", request.BuyerPhone)
            .AddInput("p_BuyerEmail", request.BuyerEmail)
            .AddInput("p_AffiliateCode", string.IsNullOrEmpty(request.AffiliateCode) ? DBNull.Value : request.AffiliateCode)

            .AddOutput("p_ResponseCode", MySqlDbType.Int64)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 1000)
            .AddOutput("p_OutOrderID", MySqlDbType.Int64)
            .AddOutput("p_OutPaymentCode", MySqlDbType.VarChar, 50)
            .AddOutput("p_OutOrderToken", MySqlDbType.Guid)
            .AddOutput("p_OutTotalAmount", MySqlDbType.Int64)
            .Build();

        dBHelper.ExecuteNonQuerySP(
            "SP_Order_CreateAndCheckout",
            pars
        );

        return new CreateOrderResponse
        {
            ResponseCode = pars.GetValue<long>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage"),
            OrderID = pars.GetValue<long>("p_OutOrderID"),
            PaymentCode = pars.GetValue<string>("p_OutPaymentCode"),
            OrderToken = pars.GetValue<Guid>("p_OutOrderToken"),
            TotalAmount = pars.GetValue<long>("p_OutTotalAmount")
        };
    }
    public OrderUpdatePDFPathResponse OrderUpdatePDFPath(OrderUpdatePDFPathRequest request)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_OrderID", request.OrderID)
            .AddInput("p_PathPDF", request.PathPDF)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();
        dBHelper.ExecuteNonQuerySP(
            "SP_Order_UpdatePathPDF",
            pars
        );
        return new OrderUpdatePDFPathResponse
        {
            ResponseCode = pars.GetValue<int>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage")
        };
    }
    public OrderConfirmResponse ConfirmOrder(long orderId)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_OrderID", orderId)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();

        dBHelper.ExecuteNonQuerySP(
            "SP_Order_Confirm",
            pars
        );

        return new OrderConfirmResponse
        {
            ResponseCode = pars.GetValue<int>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage")
        };
    }
    public CancelHoldOrderResponse CancelHoldOrder(long orderId, int partnerId)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_OrderID", orderId)
            .AddInput("p_PartnerId", partnerId)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();

        dBHelper.ExecuteNonQuerySP(
            "SP_B2B_CancelHoldOrder",
            pars
        );

        return new CancelHoldOrderResponse
        {
            ResponseCode = pars.GetValue<int>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage")
        };
    }
    public GetScheduleCalendarResponse GetScheduleCalendar(int year, int month, int showId = 0)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_Year", year)
            .AddInput("p_Month", month)
            .AddInput("p_ShowID", showId)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
            .Build();

        var results = dBHelper.GetMultipleListsSP(
            "SP_B2C_GetScheduleCalendar",
            pars,
            typeof(ScheduleCalendarDateDto),     // RS1
            typeof(ScheduleCalendarDetailDto)    // RS2
        );

        var calendarDates =
            results.Count > 0
                ? results[0].Cast<ScheduleCalendarDateDto>().ToList()
                : new List<ScheduleCalendarDateDto>();

        var schedules =
            results.Count > 1
                ? results[1].Cast<ScheduleCalendarDetailDto>().ToList()
                : new List<ScheduleCalendarDetailDto>();


        var responseCode = pars.GetValue<int>("p_ResponseCode");
        var responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return new GetScheduleCalendarResponse
        {
            CalendarDates = calendarDates,
            Schedules = schedules,
            ResponseCode = responseCode,
            ResponseMessage = responseMessage
        };
    }
    #endregion

    private void ParseJson(ShowScheduleDetailModel show)
    {
        if (show == null) return;

        if (!string.IsNullOrEmpty(show.GalleryJson))
        {
            show.Gallery = show.GalleryJson.StringToObject<List<ShowGalleryItem>>();
        }

        if (!string.IsNullOrEmpty(show.SchedulesJson))
        {
            show.Schedules = show.SchedulesJson.StringToObject<List<ShowScheduleItem>>();
        }
    }
}
