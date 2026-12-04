using DataAccess.Ticket.DTO;
using Lib.Utils.Models;

namespace DataAccess.Ticket.DAO;

public interface IPartnerOrderDAO
{
    CalculateCartDiscountResponse CalculateCartDiscount(int partnerId, List<CalculateCartSeatRequest> seats);
    CancelHoldOrderResponse CancelHoldOrder(long orderId, int partnerId);
    OrderConfirmResponse ConfirmOrder(long orderId);
    CreateOrderResponse CreateAndCheckout(CreateOrderRequest request);
    GetDebtLimitResponse GetCurrentDebtLimit(int partnerId);
    GetHomeShowsResultResponse GetHomeShowsResult(int PartnerID, int Limit);
    ShowScheduleDetailModel GetShowSchedules(int showId);
    GetScheduleDetailResultResponse GetScheduleDetailForSaleResult(int ScheduleID);
    GetShowSeatMapResponse GetShowSeatMap(int scheduleId);
    GetUpcomingShowsResultResponse GetUpcomingShowsResult(int Limit);
    GetScheduleCalendarResponse GetScheduleCalendar(int year, int month, int showId = 0);
    OrderUpdatePDFPathResponse OrderUpdatePDFPath(OrderUpdatePDFPathRequest request);
}
