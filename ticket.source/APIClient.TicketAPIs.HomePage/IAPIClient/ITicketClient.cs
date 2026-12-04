using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Lib.Utils.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace APIClient.TicketAPIs.HomePage.IAPIClient
{
    public interface ITicketClient
    {
        Task<DataResponsive<List<ClientResponse.CircusAPIs.TicketScheduleItemPriceModel>>> GetItemsForSaleBySchedule(ClientRequest.CircusAPIs.TicketGetItemsForSaleRequest requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.TicketScheduleDetailModel>> GetScheduleDetailForSale(ClientRequest.CircusAPIs.TicketGetScheduleDetailRequest requestData);
        Task<ClientResponse.CircusAPIs.TicketShowSeatMapResponse> GetShowSeatMap(ClientRequest.CircusAPIs.TicketGetShowSeatMapRequest requestData);
        Task<DataResponsive<List<ClientResponse.CircusAPIs.TicketShowSchedulesModel>>> GetShowSchedules(ClientRequest.CircusAPIs.TicketGetShowSchedulesRequest requestData);

        Task<DataResponsive<ClientResponse.CircusAPIs.TicketCalculateVoucherResponse>> CalculateVoucher(ClientRequest.CircusAPIs.TicketCalculateVoucherRequest requestData);
        Task<DataResponsive<bool>> RequestRefund(ClientRequest.CircusAPIs.TicketRequestRefundRequest requestData);
        Task<DataResponsive<bool>> TrackAffiliateClick(ClientRequest.CircusAPIs.TicketAffiliateTrackClickRequest requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.TicketAffiliateResolveShortLinkResponse>> ResolveAffiliateShortLink(ClientRequest.CircusAPIs.TicketAffiliateResolveShortLinkRequest requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.TicketCheckoutResponse>> Checkout(ClientRequest.CircusAPIs.TicketCheckoutRequest requestData);
    }
}
