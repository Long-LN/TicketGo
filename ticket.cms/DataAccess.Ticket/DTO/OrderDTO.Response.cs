using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DTO
{
    public class TicketOrderGetByIdResponse : BaseActionResponse
    {
        public long OrderID { get; set; }
        public string PaymentCode { get; set; }
        public Guid OrderToken { get; set; }
        public long? CustomerID { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public string CustomerEmail { get; set; }
        public int ScheduleId { get; set; }
        public int ShowID { get; set; }
        public string ShowName { get; set; }
        public string HallName { get; set; }
        public DateTime ScheduleTime { get; set; }
        public DateTime? ScheduleEndTime { get; set; }
        public DateTime? CheckInOpenTime { get; set; }
        public DateTime OrderTime { get; set; }
        public string PaymentMethod { get; set; }
        public int? PartnerId { get; set; }
        public string PartnerName { get; set; }
        public long SubtotalAmount { get; set; }
        public long DiscountAmount { get; set; }
        public long TotalAmount { get; set; }
        public string Status { get; set; }
        public DateTime? HoldExpiredAt { get; set; }
        public string Reason { get; set; }
        public string PartnerNote { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string TicketsJSON { get; set; }
        public string AffiliateCode { get; set; }
    }
}
