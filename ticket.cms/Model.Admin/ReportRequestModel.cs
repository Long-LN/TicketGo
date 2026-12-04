using System;
using Lib.Utils.Models;

namespace Model.Admin
{
    public class ReportSalesSummary_RequestData : RequestData
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int? ShowID { get; set; }
        public int? ScheduleID { get; set; }
        public string? KeyWord { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? AccountName { get; set; }
    }

    public class ReportSalesDetail_RequestData : RequestData
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int? ShowID { get; set; }
        public int? ScheduleID { get; set; }
        public string? KeyWord { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? AccountName { get; set; }
    }

    public class ReportCancelDetail_RequestData : RequestData
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int? ShowID { get; set; }
        public int? ScheduleID { get; set; }
        public string? CancelType { get; set; }
        public string? KeyWord { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? AccountName { get; set; }
    }
}
