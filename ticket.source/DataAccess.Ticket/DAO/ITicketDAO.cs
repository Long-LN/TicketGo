using DataAccess.Ticket.DTO;
using System;
using System.Collections.Generic;

namespace DataAccess.Ticket.DAO
{
    public interface ITicketDAO
    {
        List<TicketScheduleItemPriceDto> GetItemsForSaleBySchedule(TicketGetItemsForSaleRequest request, out int responseCode, out string responseMessage);
        
        TicketScheduleDetailDto GetScheduleDetailForSale(TicketGetScheduleDetailRequest request, out int responseCode, out string responseMessage);

        List<TicketShowSeatMapItemDto> GetShowSeatMap(TicketGetShowSeatMapRequest request, out int responseCode, out string responseMessage, out string backgroundImageUrl);

        TicketShowSchedulesDto GetShowSchedules(TicketGetShowSchedulesRequest request);

        // --- ORDER MANAGEMENT ---

        TicketGetCheckoutSeatPricesResponse GetCheckoutSeatPrices(TicketGetCheckoutSeatPricesRequest request);
        TicketOrderCreateAndCheckoutResponse CreateAndCheckoutOrder(TicketOrderCreateAndCheckoutRequest request);
        BaseActionResponse ConfirmOrder(TicketOrderConfirmRequest request);
        TicketOrderGetByIdResponse GetOrderById(TicketOrderGetByIdRequest request);
        TicketOrderGetByTokenResponse GetOrderByToken(Guid orderToken);
        BaseActionResponse AddOrderFnB(TicketOrderAddFnBRequest request);
        BaseActionResponse UpdateOrderPayment(TicketOrderPaymentUpdateRequest request);
        BaseActionResponse TrackAffiliateClick(TicketAffiliateTrackClickRequest request);
        TicketAffiliateGenerateShortLinkResponse GenerateAffiliateShortLink(TicketAffiliateGenerateShortLinkRequest request);
        TicketAffiliateResolveShortLinkResponse ResolveAffiliateShortLink(TicketAffiliateResolveShortLinkRequest request);

        // --- VOUCHER & REFUND ---

        TicketCalculateVoucherResponse CalculateVoucher(TicketCalculateVoucherRequest request);
        BaseActionResponse RequestRefund(TicketRequestRefundRequest request);
    }
}
