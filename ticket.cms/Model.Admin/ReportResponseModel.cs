using DataAccess.Ticket.DTO;

namespace Model.Admin
{
    public class ReportSalesSummary_ResponseData
    {
        public int TotalRecords { get; set; }
        public ReportSalesSummaryResponse Data { get; set; } = new ReportSalesSummaryResponse();
    }

    public class ReportSalesDetail_ResponseData
    {
        public int TotalRecords { get; set; }
        public ReportSalesDetailResponse Data { get; set; } = new ReportSalesDetailResponse();
    }

    public class ReportCancelDetail_ResponseData
    {
        public int TotalRecords { get; set; }
        public ReportCancelDetailResponse Data { get; set; } = new ReportCancelDetailResponse();
    }
}
