using System;

namespace DataAccess.Ticket.DTO
{
    /// <summary>
    /// DTO ánh xạ kết quả trả về từ SP_OrderPayment_GetStatus
    /// </summary>
    public class SuspectOrderResult
    {
        public long OrderID { get; set; }
        public string PaymentCode { get; set; }
        public string TransCode_Gateway { get; set; }
        public string PaymentMethod { get; set; }
        public long Amount { get; set; }
        public string OrderStatus { get; set; }
        public string PaymentStatus { get; set; }
        public string CustomerType { get; set; }
        public DateTime SuspectTime { get; set; }
    }
}
