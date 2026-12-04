using DataAccess.Ticket.DTO;
using Lib.Utils.Models;

namespace DataAccess.Ticket.DAO;

public interface IPartnerDAO
{
    PartnerGetProfileDto PartnerGetProfile(PartnerGetProfileRequest requestData);
    PartnerLoginResponse PartnerLogin(PartnerLoginRequest requestData);
    PartnerChangePasswordResponse PartnerChangePassword(PartnerChangePasswordRequest requestData);
    PartnerUpdateProfileResponse UpdatePartnerProfile(PartnerUpdateProfileDto requestData);
    PartnerLogoutResponse PartnerLogout(PartnerLogoutRequest requestData);
    PartnerDashboardResponse PartnerGetDashboard(int partnerId, int? year, int? month);
	PartnerDebtSummaryResponse PartnerGetDebtSummary(int partnerId);
	List<PartnerDebtHistoryResponse> PartnerGetDebtHistory(PartnerGetDebtHistoryRequest requestData, out int totalRecords);
	PartnerDebtCheckoutResponse PartnerDebtCheckout(PartnerDebtCheckoutRequest request);
	BaseActionResponse PartnerDebtPaymentUpdate(PartnerDebtPaymentUpdateRequest request);
    List<DiscountPolicyDto> GetDiscountPolicies(GetDiscountPoliciesRequest request, out int totalRecords, out int responseCode, out string responseMessage);
    List<DiscountPolicyHistoryDto> GetDiscountPolicyHistory(GetDiscountPolicyHistoryRequest request, out int responseCode, out string responseMessage);
    List<PartnerOrderListResponse> PartnerGetOrderList(PartnerGetOrderListRequest requestData, out int totalRecords, out int responseCode, out string responseMessage);
    List<PartnerOrderTicketResponse> PartnerGetOrderTickets(PartnerGetOrderTicketsRequest requestData, out int responseCode, out string responseMessage);
    PartnerOrderDetailResponse PartnerGetOrderDetail(PartnerGetOrderDetailRequest requestData, out int responseCode, out string responseMessage);
    List<PartnerOrderHistoryResponse> PartnerGetOrderHistory(PartnerGetOrderHistoryRequest requestData, out int totalRecords, out int responseCode, out string responseMessage);
    List<PartnerTicketSendHistoryResponse> PartnerGetTicketSendHistory(PartnerGetTicketSendHistoryRequest requestData, out int responseCode, out string responseMessage);
    PartnerSendTicketResponse PartnerSendTicket(PartnerSendTicketRequest requestData);
    PartnerAffiliateCodeResponse PartnerGetOrCreateAffiliateCode(int partnerId);
    List<PartnerAffiliateReportDto> PartnerGetAffiliateReport(PartnerAffiliateReportRequest requestData, out int responseCode, out string responseMessage);
    List<ShowDropdownResponse> GetShowDropdown(out int responseCode, out string responseMessage);
    List<ShowScheduleDropdownResponse> GetShowScheduleDropdown(int showId, out int responseCode, out string responseMessage);
    GeneralSalesReportResponse GetGeneralSalesReport(GeneralSalesReportRequestData request);
    TicketSalesDetailResponse GetTicketSalesDetails(TicketSalesDetailsRequestData request);
    TicketCancellationResponse GetTicketCancellations(TicketCancellationsRequestData request);
    PolicyInfoDto GetPolicy(string ContentType = "POLICY_CUSTOMER");
    ContactInfoDto GetContactInfo(string ContactType = "CUSTOMER");
    RequestRefundResponse PartnerOrderRequestRefund(RequestRefundRequest requestData);
    GetNewsByIdResponse GetNewsById(int articleId, int relatedLimit = 5);
    List<NewsDto> GetLatestNews(int limit = 6);
    List<NewsCategoryDto> GetNewsCategoryList();
    List<NewsDto> GetNewsList(NewsListRequest request, out int totalRecords);
}
