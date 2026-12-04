using Lib.Utils;
using Lib.Utils.Models;
using Model.HomePage;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Service.HomePage.IService
{
    public interface ITicketService
    {
        Task<DataResponsive<CalculateVoucherResponseData>> CalculateVoucher(CalculateVoucherRequestData requestData);
        Task<DataResponsive> CancelOrderPayment(CancelOrderPaymentRequestData requestData);
        Task<DataResponsive<CheckoutResponseData>> Checkout(CheckoutRequestData requestData);
        Task<DataResponsive<List<TicketScheduleItemPriceData>>> GetItemsForSaleBySchedule(TicketGetItemsForSaleRequestData request);
        Task<DataResponsive<TicketScheduleDetailData>> GetScheduleDetailForSale(TicketGetScheduleDetailRequestData request);
        Task<DataResponsive<List<TicketShowSchedulesData>>> GetShowSchedules(TicketGetShowSchedulesRequestData request);
        Task<TicketShowSeatMapResponseData> GetShowSeatMap(TicketGetShowSeatMapRequestData request);
        Task<DataResponsive<bool>> PartnerDebtPaymentUpdate(PartnerDebtPaymentUpdateRequestData requestData);
        Task<DataResponsive<bool>> RequestRefund(RequestRefundRequestData requestData);
        Task<DataResponsive<bool>> TrackAffiliateClick(AffiliateTrackClickRequestData requestData);
        Task<DataResponsive<AffiliateResolveShortLinkResponseData>> ResolveAffiliateShortLink(AffiliateResolveShortLinkRequestData requestData);
        Task<DataResponsive> UpdateOrderPayment(OrderPaymentUpdateRequestData requestData);
    }
}
