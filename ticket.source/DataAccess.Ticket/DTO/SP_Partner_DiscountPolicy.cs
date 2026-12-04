namespace DataAccess.Ticket.DTO;

public class DiscountPolicyDto
{
    public int PolicyID { get; set; }
    public string ApplyType { get; set; } = string.Empty;
    public int? HallId { get; set; }
    public string HallName { get; set; } = string.Empty;
    public string SeatType { get; set; } = string.Empty;
    public string DiscountType { get; set; } = string.Empty; // PERCENT | CASH
    public long DiscountValue { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public int Priority { get; set; }
}
public class GetDiscountPoliciesRequest
{
    public int PartnerID { get; set; }
    public string Status { get; set; } = ""; // ACTIVE | ALL | ACTIVE | WAITING | STOPPED
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
public class GetDiscountPolicyHistoryRequest
{
    public string ApplyType { get; set; } = string.Empty; // SYSTEM | PARTNER
    public int? HallId { get; set; }
    public string SeatType { get; set; } = string.Empty;
    public int PartnerID { get; set; }
    public int? PolicyID { get; set; }
}
public class DiscountPolicyHistoryDto
{
    public long HistoryID { get; set; }
    public int PolicyID { get; set; }
    public string HallName { get; set; } = string.Empty;
    public string SeatType { get; set; } = string.Empty;
    public string DiscountDesc { get; set; } = string.Empty; // "10%" hoặc "50,000 VNĐ"
    public DateTime UpdatedTime { get; set; }
    public string ActionType { get; set; } = string.Empty; // INSERT | UPDATE | DELETE
    public string StatusName { get; set; } = string.Empty; // Hiệu lực | Hết hiệu lực...
    public string Reason { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
}