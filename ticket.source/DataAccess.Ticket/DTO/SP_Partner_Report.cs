using Lib.Utils.Models;

namespace DataAccess.Ticket.DTO;

public class GeneralSalesReportRequestData : PagingRequest
{
    public int PartnerID { get; set; }
    public int? ShowID { get; set; }
    public string Keyword { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}
public class GeneralSalesReportDto
{
    public string ShowName { get; set; }
    public DateTime StartTime { get; set; }
    // Đơn vé
    public int TotalOrders { get; set; }
    public int SuccessOrders { get; set; }
    public int CancelOrders { get; set; }
    // Số ghế
    public int TotalSeats { get; set; }
    public int SuccessSeats { get; set; }
    public int CancelSeats { get; set; }
    // Check-in
    public int CheckedInSeats { get; set; }
    public int NotCheckedInSeats { get; set; }
    // Doanh thu
    public long GrossRevenue { get; set; }
    public long TotalDiscount { get; set; }
    public long CommissionAmount { get; set; }
    public long NetRevenue { get; set; }
}

public class GeneralSalesReportResponse : BaseActionResponse
{
    public int TotalRecords { get; set; }
    public List<GeneralSalesReportDto> ListData { get; set; } = new List<GeneralSalesReportDto>();
}

public class TicketSalesDetailDto
{
    public DateTime OrderTime { get; set; }
    public string OrderCode { get; set; }
    public string ShowName { get; set; }
    public DateTime StartTime { get; set; }
    public string CustomerName { get; set; }
    public string CustomerEmail { get; set; }
    public string CustomerPhone { get; set; }
    public int SeatCount { get; set; }
    public long SubtotalAmount { get; set; }
    public long DiscountAmount { get; set; }
    public long TotalAmount { get; set; }
    public string PartnerNote { get; set; }
}

public class TicketSalesDetailsRequestData : PagingRequest
{
    public int PartnerID { get; set; }
    public int? ShowID { get; set; }
    public int? ScheduleId { get; set; }
    public string? Keyword { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class TicketSalesDetailResponse : BaseActionResponse
{
    public int TotalRecords { get; set; }
    public List<TicketSalesDetailDto> ListData { get; set; } = new List<TicketSalesDetailDto>();
}
public class TicketCancellationsRequestData : PagingRequest
{
    public int PartnerID { get; set; }
    public int? ShowID { get; set; }
    public int? ScheduleId { get; set; }
    public string? Keyword { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class TicketCancellationDto
{
    public DateTime PurchaseTime { get; set; }
    public DateTime CancelTime { get; set; }
    public string OrderCode { get; set; }
    public string ShowName { get; set; }
    public DateTime StartTime { get; set; }
    public string CustomerName { get; set; }
    public string CustomerEmail { get; set; }
    public string CustomerPhone { get; set; }
    public int SeatCount { get; set; }
    public long SubtotalAmount { get; set; }
    public long DiscountAmount { get; set; }
    public long TotalAmount { get; set; }
    public string PartnerNote { get; set; }
    public string CancelReason { get; set; }
}

public class TicketCancellationResponse : BaseActionResponse
{
    public List<TicketCancellationDto> ListData { get; set; } = new List<TicketCancellationDto>();
    public int TotalRecords { get; set; }
}

public class PartnerAffiliateCodeResponse : BaseActionResponse
{
    public string AffiliateCode { get; set; } = string.Empty;
}

public class PartnerAffiliateReportRequest
{
    public int PartnerID { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class PartnerAffiliateReportDto
{
    public int ShowID { get; set; }
    public string ShowName { get; set; } = string.Empty;
    public string AffiliateCode { get; set; } = string.Empty;
    public string GeneratedUrl { get; set; } = string.Empty;
    public int ClickCount { get; set; }
    public int? TotalOrders { get; set; }
    public int PaidOrders { get; set; }
    public long TotalRevenueGenerated { get; set; }
    public long TotalCommissionEarned { get; set; }
}

public class PolicyInfoDto
{
    public string ContentHTML { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class ContactInfoDto
{
    public string Representative { get; set; }
    public string Phone { get; set; }
    public string Fax { get; set; }
    public string Email { get; set; }
    public string Address { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
