using System;
using System.Threading;
using System.Threading.Tasks;

namespace Service.Admin.Helper
{
    public interface ITicketCancelEmailService
    {
        Task<TicketCancelEmailResult> SendAsync(TicketCancelEmailMessage message, CancellationToken cancellationToken = default);
    }

    public class TicketCancelEmailMessage
    {
        public string TemplateName { get; set; } = string.Empty;
        public string ToEmail { get; set; } = string.Empty;
        public string TransactionCode { get; set; } = string.Empty;
        public string ManualSubject { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string ShowName { get; set; } = string.Empty;
        public string ShowTime { get; set; } = string.Empty;
        public string TicketCode { get; set; } = string.Empty;
        public DateTime? BookingTime { get; set; }
        public string SeatList { get; set; } = string.Empty;
        public int SeatCount { get; set; }
        public decimal TotalRefundAmount { get; set; }
        public string ContactInfo { get; set; } = string.Empty;
    }

    public class TicketCancelEmailResult
    {
        public bool Success { get; set; }
        public string State { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}
