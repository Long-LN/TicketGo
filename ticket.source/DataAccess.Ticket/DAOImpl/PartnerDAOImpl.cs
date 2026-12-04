using MySqlConnector;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Newtonsoft.Json;
using System.Data;

namespace DataAccess.Ticket.DAOImpl;

public class PartnerDAOImpl : IPartnerDAO
{

    private readonly IMySQLHelper dBHelper;

    public PartnerDAOImpl(IMySQLHelperFactory dBHelperFactory)
    {
        this.dBHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
    }

    #region Partner Authenticate
    public PartnerLoginResponse PartnerLogin(PartnerLoginRequest requestData)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_Username", requestData.Username ?? (object)DBNull.Value)
            .AddInput("p_PasswordHash", requestData.PasswordHash ?? (object)DBNull.Value)
            .AddInput("p_DeviceDetail", requestData.DeviceDetail ?? (object)DBNull.Value)
            .AddInput("p_DeviceType", requestData.DeviceType ?? (object)DBNull.Value)
            .AddInput("p_ClientIP", requestData.ClientIP ?? (object)DBNull.Value)
            .AddInput("p_TokenExpireHours", requestData.TokenExpireHours)

            .AddOutput("p_PartnerID", MySqlDbType.Int32)
            .AddOutput("p_PartnerName", MySqlDbType.VarChar, 255)
            .AddOutput("p_AccessToken", MySqlDbType.VarChar, 100)
            .AddOutput("p_TokenExpiredAt", MySqlDbType.DateTime)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)

            .Build();

        var result = dBHelper.ExecuteNonQuerySP("SP_Partner_Login", pars);

        var response = new PartnerLoginResponse();

        response.PartnerID = pars.GetValue<int>("p_PartnerID");
        response.PartnerName = pars.GetValue<string>("p_PartnerName") ?? "";
        response.AccessToken = pars.GetValue<string>("p_AccessToken") ?? "";
        response.TokenExpiredAt = pars.GetValue<DateTime?>("p_TokenExpiredAt");
        response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
        response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return response;
    }
    public PartnerGetProfileDto PartnerGetProfile(PartnerGetProfileRequest requestData)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_PartnerID", requestData.PartnerID)
            .Build();

        var response = dBHelper.GetInstanceSP<PartnerGetProfileDto>("SP_Partner_GetProfile", pars);
        return response;
    }

    public PartnerChangePasswordResponse PartnerChangePassword(PartnerChangePasswordRequest requestData)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_PartnerID", requestData.PartnerID)
            .AddInput("p_OldPasswordHash", requestData.OldPasswordHash ?? (object)DBNull.Value)
            .AddInput("p_NewPasswordHash", requestData.NewPasswordHash ?? (object)DBNull.Value)

            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)

            .Build();

        var result = dBHelper.ExecuteNonQuerySP("SP_Partner_ChangePassword", pars);

        var response = new PartnerChangePasswordResponse();

        response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
        response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return response;
    }
    public PartnerUpdateProfileResponse UpdatePartnerProfile(PartnerUpdateProfileDto requestData)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()

            .AddInput("p_PartnerID", requestData.PartnerID)
            .AddInput("p_DOB", requestData.DOB.HasValue ? requestData.DOB.Value : (object)DBNull.Value)
            .AddInput("p_Gender", requestData.Gender)
            .AddInput("p_IDCard", requestData.IDCard ?? (object)DBNull.Value)
            .AddInput("p_ProvinceID", requestData.ProvinceID)
            .AddInput("p_WardID", requestData.WardID)
            .AddInput("p_CountryID", requestData.CountryID)

            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)

            .Build();

        var result = dBHelper.ExecuteNonQuerySP("SP_Partner_UpdateProfile", pars);

        var response = new PartnerUpdateProfileResponse();

        response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
        response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return response;
    }
    public PartnerLogoutResponse PartnerLogout(PartnerLogoutRequest requestData)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_AccessToken", requestData.AccessToken ?? (object)DBNull.Value)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();
        var result = dBHelper.ExecuteNonQuerySP("SP_Partner_Logout", pars);
        var response = new PartnerLogoutResponse();
        response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
        response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
        return response;
    }
    #endregion

    #region Dashboard
    public PartnerDashboardResponse PartnerGetDashboard(int partnerId, int? year, int? month)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_PartnerID", partnerId)
            .AddInput("p_Year", year)
            .AddInput("p_Month", month)

            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)

            .Build();
        var result = dBHelper.GetInstanceSP<PartnerDashboardResponse>(
            "SP_Partner_GetDashboard",
            pars
        );
        if (result != null)
        {
            result.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            result.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
        }
        return result;
    }
    #endregion

    #region Debt
    public PartnerDebtSummaryResponse PartnerGetDebtSummary(int partnerId)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_PartnerID", partnerId)

            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)

            .Build();

        var result = dBHelper.GetInstanceSP<PartnerDebtSummaryResponse>(
            "SP_Partner_GetDebtSummary",
            pars
        );

        result.ResponseCode = pars.GetValue<int>("p_ResponseCode");
        result.ResponseMessage = pars.GetValue<string>("p_ResponseMessage");

        return result;
    }
    public List<PartnerDebtHistoryResponse> PartnerGetDebtHistory(PartnerGetDebtHistoryRequest request, out int totalRecords)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_Keyword", request.Keyword)
            .AddInput("p_PartnerID", request.PartnerID)
            .AddInput("p_TransactionType", request.TransactionType)
            .AddInput("p_Status", request.Status)
            .AddInput("p_FromDate", request.FromDate)
            .AddInput("p_ToDate", request.ToDate)
            .AddInput("p_PageIndex", request.PageIndex)
            .AddInput("p_PageSize", request.PageSize)
            .AddOutput("p_TotalRecords", MySqlDbType.Int32)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();

        var result = dBHelper.GetListSP<PartnerDebtHistoryResponse>(
            "SP_Partner_GetDebtHistory",
            pars
        );
        totalRecords = pars.GetValue<int>("p_TotalRecords");
        return result;
    }
    public PartnerDebtCheckoutResponse PartnerDebtCheckout(PartnerDebtCheckoutRequest request)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()

            .AddInput("p_PartnerID", request.PartnerID)
            .AddInput("p_Amount", request.Amount)
            .AddInput("p_PaymentMethod", request.PaymentMethod)

            .AddOutput("p_PaymentCode", MySqlDbType.VarChar, 50)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)

            .Build();

        dBHelper.ExecuteNonQuerySP("SP_Partner_DebtCheckout", pars);

        return new PartnerDebtCheckoutResponse
        {
            PaymentCode = pars.GetValue<string>("p_PaymentCode"),
            ResponseCode = pars.GetValue<int>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage")
        };
    }
    public BaseActionResponse PartnerDebtPaymentUpdate(PartnerDebtPaymentUpdateRequest request)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_PaymentCode", request.PaymentCode)
            .AddInput("p_TransCode_Gateway", request.TransCode_Gateway)
            .AddInput("p_GatewayStatus", request.GatewayStatus)
            .AddInput("p_PaymentMethod", request.PaymentMethod)
            .AddInput("p_BankCode", request.BankCode)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();

        dBHelper.ExecuteNonQuerySP("SP_Partner_DebtPayment_Update", pars);
        return new BaseActionResponse
        {
            ResponseCode = pars.GetValue<int>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage")
        };
    }
    #endregion

    #region Discount Policy
    public List<DiscountPolicyDto> GetDiscountPolicies(GetDiscountPoliciesRequest request, out int totalRecords, out int responseCode, out string responseMessage)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_PartnerID", request.PartnerID)
            .AddInput("p_Status", request.Status)
            .AddInput("p_PageIndex", request.PageIndex)
            .AddInput("p_PageSize", request.PageSize)
            .AddOutput("p_TotalRecords", MySqlDbType.Int32)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();

        var list = dBHelper.GetListSP<DiscountPolicyDto>("SP_Partner_GetDiscountPolicies", pars);

        totalRecords = pars.GetValue<int>("p_TotalRecords");
        responseCode = pars.GetValue<int>("p_ResponseCode");
        responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return list ?? new List<DiscountPolicyDto>();
    }
    public List<DiscountPolicyHistoryDto> GetDiscountPolicyHistory(GetDiscountPolicyHistoryRequest request, out int responseCode, out string responseMessage)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_ApplyType", request.ApplyType)
            .AddInput("p_HallId", request.HallId)
            .AddInput("p_SeatType", request.SeatType)
            .AddInput("p_PartnerID", request.PartnerID)
            .AddInput("p_PolicyID", request.PolicyID)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
            .Build();

        var list = dBHelper.GetListSP<DiscountPolicyHistoryDto>("SP_Partner_DiscountPolicyHistory_GetList", pars);

        responseCode = pars.GetValue<int>("p_ResponseCode");
        responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return list ?? new List<DiscountPolicyHistoryDto>();
    }
    #endregion

    #region Partner Order
    public List<PartnerOrderListResponse> PartnerGetOrderList(PartnerGetOrderListRequest requestData, out int totalRecords, out int responseCode, out string responseMessage)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()

            .AddInput("p_PartnerID", requestData.PartnerID)
            .AddInput("p_ShowID", requestData.ShowID ?? (object)DBNull.Value)
            .AddInput("p_ScheduleID", requestData.ScheduleID ?? (object)DBNull.Value)
            .AddInput("p_OrderStatus", requestData.OrderStatus ?? (object)DBNull.Value)
            .AddInput("p_Keyword", requestData.Keyword ?? (object)DBNull.Value)
            .AddInput("p_FromDate", requestData.FromDate ?? (object)DBNull.Value)
            .AddInput("p_ToDate", requestData.ToDate ?? (object)DBNull.Value)
            .AddInput("p_SaleChannel", requestData.SaleChannel ?? (object)DBNull.Value) //Affiliate_B2B, Portal_B2B_Debt
            .AddInput("p_PageIndex", requestData.PageIndex)
            .AddInput("p_PageSize", requestData.PageSize)
            .AddOutput("p_TotalRecords", MySqlDbType.Int32)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)

            .Build();

        var result = dBHelper.GetListSP<PartnerOrderListResponse>(
            "SP_Partner_GetOrderList",
            pars
        );

        totalRecords = pars.GetValue<int>("p_TotalRecords");
        responseCode = pars.GetValue<int>("p_ResponseCode");
        responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return result;
    }
    public PartnerOrderDetailResponse PartnerGetOrderDetail(PartnerGetOrderDetailRequest requestData, out int responseCode, out string responseMessage)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()

            .AddInput("p_PartnerID", requestData.PartnerID)
            .AddInput("p_OrderID", requestData.OrderID)

            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)

            .Build();
        var result = dBHelper.GetInstanceSP<PartnerOrderDetailResponse>(
            "SP_Partner_GetOrderDetail",
            pars
        );
        responseCode = pars.GetValue<int>("p_ResponseCode");
        responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return result;
    }
    public List<PartnerTicketSendHistoryResponse> PartnerGetTicketSendHistory(PartnerGetTicketSendHistoryRequest requestData, out int responseCode, out string responseMessage)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()

            .AddInput("p_OrderID", requestData.OrderID)
            .AddInput("p_PartnerID", requestData.PartnerID)

            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)

            .Build();

        var result = dBHelper.GetListSP<PartnerTicketSendHistoryResponse>(
            "SP_Partner_GetTicketSendHistory",
            pars
        );

        responseCode = pars.GetValue<int>("p_ResponseCode");
        responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return result;
    }
    public List<PartnerOrderTicketResponse> PartnerGetOrderTickets(PartnerGetOrderTicketsRequest requestData, out int responseCode, out string responseMessage)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()

            .AddInput("p_PartnerID", requestData.PartnerID)
            .AddInput("p_OrderID", requestData.OrderID)
            .AddInput("p_Keyword", requestData.Keyword ?? (object)DBNull.Value)
            .AddInput("p_CheckInStatus", requestData.CheckInStatus ?? (object)DBNull.Value)

            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)

            .Build();

        var result = dBHelper.GetListSP<PartnerOrderTicketResponse>(
            "SP_Partner_GetOrderTickets",
            pars
        );

        responseCode = pars.GetValue<int>("p_ResponseCode");
        responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return result;
    }
    public List<PartnerOrderHistoryResponse> PartnerGetOrderHistory(PartnerGetOrderHistoryRequest requestData, out int totalRecords, out int responseCode, out string responseMessage)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()

            .AddInput("p_PartnerID", requestData.PartnerID)
            .AddInput("p_ShowID", requestData.ShowID)
            .AddInput("p_ScheduleID", requestData.ScheduleID)
            .AddInput("p_OrderStatus", requestData.OrderStatus)
            .AddInput("p_Keyword", requestData.Keyword)
            .AddInput("p_FromDate", requestData.FromDate)
            .AddInput("p_ToDate", requestData.ToDate)
            .AddInput("p_PageIndex", requestData.PageIndex)
            .AddInput("p_PageSize", requestData.PageSize)

            .AddOutput("p_TotalRecords", MySqlDbType.Int32)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)

            .Build();

        var result = dBHelper.GetListSP<PartnerOrderHistoryResponse>(
            "SP_Partner_GetOrderHistory",
            pars
        );

        totalRecords = pars.GetValue<int>("p_TotalRecords");
        responseCode = pars.GetValue<int>("p_ResponseCode");
        responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return result;
    }
    public PartnerSendTicketResponse PartnerSendTicket(PartnerSendTicketRequest requestData)
    {
        var response = new PartnerSendTicketResponse();

        var pars = MySqlParameterExtention.CreateMySqlParameters()

            .AddInput("p_OrderID", requestData.OrderID)
            .AddInput("p_PartnerID", requestData.PartnerID)
            .AddInput("p_Channel", requestData.Channel)
            .AddInput("p_Recipient", requestData.Recipient)
            .AddInput("p_SentBy", requestData.SentBy)
            .AddInput("p_SeatList", requestData.SeatList ?? (object)DBNull.Value)
            .AddInput("p_SendStatus", requestData.SendStatus)
            .AddInput("p_FailReason", requestData.FailReason ?? (object)DBNull.Value)

            .AddOutput("p_LogID", MySqlDbType.Int64)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)

            .Build();

        dBHelper.ExecuteNonQuerySP("SP_Partner_SendTicket", pars);

        response.LogID = pars.GetValue<long>("p_LogID");
        response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
        response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage");

        return response;
    }
    public PartnerAffiliateCodeResponse PartnerGetOrCreateAffiliateCode(int partnerId)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_PartnerID", partnerId)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .AddOutput("p_AffiliateCode", MySqlDbType.VarChar, 50)
            .Build();

        dBHelper.ExecuteNonQuerySP("SP_Partner_GetOrCreateAffiliateCode", pars);

        return new PartnerAffiliateCodeResponse
        {
            ResponseCode = pars.GetValue<int>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "",
            AffiliateCode = pars.GetValue<string>("p_AffiliateCode") ?? ""
        };
    }

    public List<PartnerAffiliateReportDto> PartnerGetAffiliateReport(PartnerAffiliateReportRequest requestData, out int responseCode, out string responseMessage)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_PartnerID", requestData.PartnerID)
            .AddInput("p_FromDate", requestData.FromDate ?? (object)DBNull.Value)
            .AddInput("p_ToDate", requestData.ToDate ?? (object)DBNull.Value)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();

        var result = dBHelper.GetListSP<PartnerAffiliateReportDto>(
            "SP_Partner_GetAffiliateReport",
            pars
        );

        responseCode = pars.GetValue<int>("p_ResponseCode");
        responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return result ?? new List<PartnerAffiliateReportDto>();
    }

    public List<ShowDropdownResponse> GetShowDropdown(out int responseCode, out string responseMessage)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()

            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)

            .Build();

        var result = dBHelper.GetListSP<ShowDropdownResponse>(
            "SP_Show_GetListForDropdown",
            pars
        );

        responseCode = pars.GetValue<int>("p_ResponseCode");
        responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return result;
    }
    public List<ShowScheduleDropdownResponse> GetShowScheduleDropdown(int showId, out int responseCode, out string responseMessage)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()

            .AddInput("p_ShowID", showId)

            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)

            .Build();

        var result = dBHelper.GetListSP<ShowScheduleDropdownResponse>(
            "SP_ShowSchedule_GetListForDropdown",
            pars
        );

        responseCode = pars.GetValue<int>("p_ResponseCode");
        responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return result;
    }
    public RequestRefundResponse PartnerOrderRequestRefund(RequestRefundRequest requestData)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_PartnerID", requestData.PartnerID)
            .AddInput("p_OrderID", requestData.OrderID)
            .AddInput("p_Reason", requestData.Reason)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();
        dBHelper.ExecuteNonQuerySP("SP_B2B_RequestRefund", pars);
        return new RequestRefundResponse
        {
            ResponseCode = pars.GetValue<int>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
        };
    }
    #endregion

    #region Report
    public GeneralSalesReportResponse GetGeneralSalesReport(GeneralSalesReportRequestData request)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_CurrentPartnerId", request.PartnerID)
            .AddInput("p_ShowID", request.ShowID)
            .AddInput("p_Keyword", request.Keyword)
            .AddInput("p_FromDate", request.FromDate)
            .AddInput("p_ToDate", request.ToDate)
            .AddInput("p_PageIndex", request.PageIndex)
            .AddInput("p_PageSize", request.PageSize)

            .AddOutput("p_TotalRecords", MySqlDbType.Int32)
            .AddOutput("p_ResponseCode", MySqlDbType.Int64)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
            .Build();

        var list = dBHelper.GetListSP<GeneralSalesReportDto>("SP_B2B_Report_GeneralSales", pars);
        var response = new GeneralSalesReportResponse
        {
            ListData = list ?? new List<GeneralSalesReportDto>(),
            TotalRecords = pars.GetValue<int>("p_TotalRecords"),
            ResponseCode = (int)pars.GetValue<long>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
        };
        return response;
    }
    public TicketSalesDetailResponse GetTicketSalesDetails(TicketSalesDetailsRequestData request)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_CurrentPartnerId", request.PartnerID)
            .AddInput("p_ShowID", request.ShowID)
            .AddInput("p_ScheduleId", request.ScheduleId)
            .AddInput("p_Keyword", request.Keyword)
            .AddInput("p_FromDate", request.FromDate)
            .AddInput("p_ToDate", request.ToDate)
            .AddInput("p_PageIndex", request.PageIndex)
            .AddInput("p_PageSize", request.PageSize)
            // Output
            .AddOutput("p_TotalRecords", MySqlDbType.Int32)
            .AddOutput("p_ResponseCode", MySqlDbType.Int64)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
            .Build();

        var list = dBHelper.GetListSP<TicketSalesDetailDto>("SP_B2B_Report_TicketSalesDetails", pars);

        return new TicketSalesDetailResponse
        {
            ListData = list ?? new List<TicketSalesDetailDto>(),
            TotalRecords = pars.GetValue<int>("p_TotalRecords"),
            ResponseCode = (int)pars.GetValue<long>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
        };
    }
    public TicketCancellationResponse GetTicketCancellations(TicketCancellationsRequestData request)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_CurrentPartnerId", request.PartnerID)
            .AddInput("p_ShowID", request.ShowID)
            .AddInput("p_ScheduleId", request.ScheduleId)
            .AddInput("p_Keyword", request.Keyword)
            .AddInput("p_FromDate", request.FromDate)
            .AddInput("p_ToDate", request.ToDate)
            .AddInput("p_PageIndex", request.PageIndex)
            .AddInput("p_PageSize", request.PageSize)
            // Output parameters
            .AddOutput("p_TotalRecords", MySqlDbType.Int32)
            .AddOutput("p_ResponseCode", MySqlDbType.Int64)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
            .Build();

        var list = dBHelper.GetListSP<TicketCancellationDto>("SP_B2B_Report_TicketCancellations", pars);

        return new TicketCancellationResponse
        {
            ListData = list ?? new List<TicketCancellationDto>(),
            TotalRecords = pars.GetValue<int>("p_TotalRecords"),
            ResponseCode = (int)pars.GetValue<long>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
        };
    }
    #endregion

    #region Contact and Policy
    public PolicyInfoDto GetPolicy(string ContentType = "POLICY_CUSTOMER")
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_ContentType", ContentType)
            .Build();
        var result = dBHelper.GetInstanceSP<PolicyInfoDto>(
            "SP_Policy_Get",
            pars
        );
        return result;
    }
    public ContactInfoDto GetContactInfo(string ContactType = "CUSTOMER")
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_ContactType", ContactType)
            .Build();
        var result = dBHelper.GetInstanceSP<ContactInfoDto>(
            "SP_Contact_Get",
            pars
        );
        return result;
    }
    #endregion

    #region News
    public GetNewsByIdResponse GetNewsById(int articleId, int relatedLimit = 5)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_ArticleID", articleId)
            .AddInput("p_RelatedLimit", relatedLimit)
            .Build();

        var results = dBHelper.GetMultipleListsSP(
            "SP_News_GetById",
            pars,
            typeof(NewsArticleDetailDto),     // RS1
            typeof(NewsArticleRelatedDto),    // RS2
            typeof(NewsArticleNavigationDto)  // RS3
        );

        // ================= RS1 =================
        var article =
            results.Count > 0
                ? results[0].Cast<NewsArticleDetailDto>().FirstOrDefault()
                : null;

        // ================= RS2 =================
        var related =
            results.Count > 1
                ? results[1].Cast<NewsArticleRelatedDto>().ToList()
                : new List<NewsArticleRelatedDto>();

        // ================= RS3 =================
        var navigation =
            results.Count > 2
                ? results[2].Cast<NewsArticleNavigationDto>().ToList()
                : new List<NewsArticleNavigationDto>();

        var prev = navigation.FirstOrDefault(x => x.Direction == "PREV");
        var next = navigation.FirstOrDefault(x => x.Direction == "NEXT");

        return new GetNewsByIdResponse
        {
            Article = article,
            RelatedArticles = related,
            Prev = prev,
            Next = next
        };
    }
    public List<NewsDto> GetLatestNews(int limit = 6)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_Limit", limit)
            .Build();

        var results = dBHelper.GetListSP<NewsDto>("SP_News_GetLatest", pars);
        return results?.Cast<NewsDto>().ToList()
               ?? new List<NewsDto>();
    }
    public List<NewsCategoryDto> GetNewsCategoryList()
    {
        var list = dBHelper.GetListSP<NewsCategoryDto>("SP_NewsCategory_GetList");
        return list ?? new List<NewsCategoryDto>();
    }
    public List<NewsDto> GetNewsList(NewsListRequest request, out int totalRecords)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_CategoryID", request.CategoryID ?? (object)DBNull.Value)
            .AddInput("p_PageIndex", request.PageIndex)
            .AddInput("p_PageSize", request.PageSize)
            .AddOutput("p_TotalRecords", MySqlDbType.Int32)
            .Build();

        var list = dBHelper.GetListSP<NewsDto>("SP_News_GetList", pars);
        totalRecords = pars.GetValue<int>("p_TotalRecords");

        return list ?? new List<NewsDto>();
    }
    #endregion

}
