using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DTO
{
    public class OrderPaymentUpdateRequest
    {
        public string PaymentCode { get; set; }
        public string TransCodeGateway { get; set; }
        public long Amount { get; set; }
        /// <summary>
        /// 'SUCCESS','FAILED','CANCELED','CANCELED_TIMEOUT','REFUNDED'
        /// </summary>
        public string GatewayStatus { get; set; }
        public string Reason { get; set; }
        public string ResponsePayload { get; set; }
        public string PaymentMethod { get; set; }
    }

    public class TicketOrderGetByIdRequest
    {
        public long? OrderID { get; set; }
        public string PaymentCode { get; set; }
    }
}
