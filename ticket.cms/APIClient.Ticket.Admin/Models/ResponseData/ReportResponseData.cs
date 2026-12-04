using System;
using System.Collections.Generic;

namespace APIClient.Ticket.Admin.Models
{
    public partial class ClientResponse
    {
        public partial class TicketAPIsAdmin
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

            public class ReportSalesSummary
            {
                public int ScheduleId { get; set; }
                public string ShowName { get; set; }
                public DateTime StartTime { get; set; }

                public int TotalOrderCount { get; set; }
                public int PaidOrderCount { get; set; }
                public int CanceledOrderCount { get; set; }

                public int TotalSeatCount { get; set; }
                public int PaidSeatCount { get; set; }
                public int CanceledSeatCount { get; set; }

                public int CheckedInSeats { get; set; }
                public int NotCheckedInSeats { get; set; }

                public decimal OccupancyRate { get; set; }

                public long TotalRevenue { get; set; }
            }

            public class ReportSalesSummaryFooter
            {
                public int TotalSchedules { get; set; }

                public int SumTotalOrderCount { get; set; }
                public int SumPaidOrderCount { get; set; }
                public int SumCanceledOrderCount { get; set; }

                public int SumTotalSeatCount { get; set; }
                public int SumPaidSeatCount { get; set; }
                public int SumCanceledSeatCount { get; set; }

                public int SumCheckedInSeats { get; set; }
                public int SumNotCheckedInSeats { get; set; }

                public long SumTotalRevenue { get; set; }
            }

            public class ReportSalesSummaryResponse
            {
                public List<ReportSalesSummary> GridData { get; set; } = new List<ReportSalesSummary>();
                public ReportSalesSummaryFooter Footer { get; set; } = new ReportSalesSummaryFooter();
            }

            public class ReportSalesDetail
            {
                public string STT { get; set; }
                public DateTime OrderTime { get; set; }
                public string OrderTimeStr { get; set; }
                public string OrderCode { get; set; }

                public string TransactionCode { get; set; }
                public string PartnerCode { get; set; }

                public string ShowName { get; set; }
                public string HallName { get; set; }
                public DateTime? ScheduleTime { get; set; }
                public string ScheduleTimeStr { get; set; }

                public string CustomerName { get; set; }
                public string CustomerEmail { get; set; }
                public string CustomerPhone { get; set; }

                public int SeatCount { get; set; }
                public string SeatNames { get; set; }

                public string OrderValue { get; set; }
                public long FeeAmount { get; set; }
                public string VoucherCode { get; set; }
                public decimal DiscountAmount { get; set; }
                public decimal FinalAmount { get; set; }

                public string PaymentMethod { get; set; }
                public string Description { get; set; }
            }

            public class ReportSalesDetailFooter
            {
                public int TotalRecords { get; set; }
                public int SumSeatCount { get; set; }
                public string SumOrderValue { get; set; }
                public decimal SumFeeAmount { get; set; }
                public decimal SumDiscountAmount { get; set; }
                public decimal SumFinalAmount { get; set; }
            }

            public class ReportSalesDetailResponse
            {
                public List<ReportSalesDetail> GridData { get; set; } = new List<ReportSalesDetail>();
                public ReportSalesDetailFooter Footer { get; set; } = new ReportSalesDetailFooter();
            }

            public class ReportCancelDetail
            {
                public string STT { get; set; }
                public string PurchaseTime { get; set; }
                public string CancelTime { get; set; }

                public string OrderCode { get; set; }
                public string ShowName { get; set; }
                public string ScheduleTime { get; set; }

                public string CustomerName { get; set; }
                public string CustomerEmail { get; set; }
                public string CustomerPhone { get; set; }

                public int SeatCount { get; set; }

                public long OrderValue { get; set; }
                public long FeeAmount { get; set; }
                public long FinalAmount { get; set; }

                public string PaymentMethod { get; set; }
                public string Description { get; set; }

                public string CancelType { get; set; }
                public string CancelReason { get; set; }
            }

            public class ReportCancelDetailFooter
            {
                public int TotalRecords { get; set; }
                public int TotalSeatCount { get; set; }
                public decimal TotalOrderValue { get; set; }
                public decimal TotalFeeAmount { get; set; }
                public decimal TotalFinalAmount { get; set; }
            }

            public class ReportCancelDetailResponse
            {
                public List<ReportCancelDetail> GridData { get; set; } = new List<ReportCancelDetail>();
                public ReportCancelDetailFooter Footer { get; set; } = new ReportCancelDetailFooter();
            }
        }
    }
}
