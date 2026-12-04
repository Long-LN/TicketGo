using System;
using System.ComponentModel.DataAnnotations;
using Lib.Utils.Models;

namespace Model.Admin
{
    public class TicketRevokeLocal_RequestData : Lib.Utils.Models.RequestData
    {
        public long TicketId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string ActionBy { get; set; } = string.Empty;
    }
    public class TicketShowDropdown_RequestData : RequestData
    {
        public string Keyword { get; set; }
    }

    public class TicketScheduleDropdown_RequestData : RequestData
    {
        public int? ShowId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class TicketStatusOptions_RequestData : RequestData
    {
    }

    public class TicketGetList_RequestData : RequestData
    {
        public string Keyword { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int? ShowId { get; set; }
        public int? ScheduleId { get; set; }
        public string CustomerType { get; set; }
        public string OrderStatus { get; set; }
        public string TransactionStatus { get; set; }

        [Range(1, int.MaxValue)]
        public int PageIndex { get; set; } = 1;

        [Range(1, 10000)]
        public int PageSize { get; set; } = 20;
    }

    public class TicketGetDetail_RequestData : RequestData
    {
        [Range(1, long.MaxValue)]
        public long OrderId { get; set; }
    }

    public class TicketCancel_RequestData : RequestData
    {
        [Range(1, long.MaxValue)]
        public long OrderId { get; set; }

        public string Reason { get; set; }
        public string ActionBy { get; set; }
    }

    public class TicketRefundFailed_RequestData : RequestData
    {
        [Range(1, long.MaxValue)]
        public long OrderId { get; set; }

        public string Reason { get; set; }
        public string ActionBy { get; set; }
    }
}
