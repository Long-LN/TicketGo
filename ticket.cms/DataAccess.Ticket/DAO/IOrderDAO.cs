using DataAccess.Ticket.DTO;
using System.Collections.Generic;

namespace DataAccess.Ticket.DAO
{
    public interface IOrderDAO
    {
        BaseActionResponse UpdateOrderPayment(OrderPaymentUpdateRequest request);
        BaseActionResponse StartProcessingOrderPayment(string paymentCode);
        List<SuspectOrderResult> GetListOrderByStatus(string status = "SUSPECT");
        TicketOrderGetByIdResponse GetOrderById(TicketOrderGetByIdRequest request);
    }
}
