using Lib.Utils.Models;

namespace DataAccess.Ticket.DTO;

public class PartnerOrderListResponse
{
    public long OrderID { get; set; }
    public string PaymentCode { get; set; } = string.Empty;
    public int ShowID { get; set; }
    public string ShowName { get; set; } = string.Empty;
    public int ScheduleId { get; set; }
    public DateTime ScheduleTime { get; set; }
    public DateTime OrderTime { get; set; }
    public long SubtotalAmount { get; set; }
    public long DiscountAmount { get; set; }
    public long TotalAmount { get; set; }
    public string OrderStatus { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string GhiChu { get; set; } = string.Empty;
    public DateTime? HoldExpiredAt { get; set; }
    public string? BuyerName { get; set; } = string.Empty;
    public string? BuyerEmail { get; set; } = string.Empty;
    public string? BuyerPhone { get; set; } = string.Empty;
    public int TotalTickets { get; set; }
    public string? SeatNames { get; set; } = string.Empty;
    public string? SaleChannel { get; set; } = string.Empty;
    public string? HinhThuc { get; set; } = string.Empty;
    public string? AffiliateCode { get; set; } = string.Empty;
    public long CommissionAmount { get; set; }
}

public class PartnerGetOrderListRequest
{
    public int PartnerID { get; set; }
    public int? ShowID { get; set; }
    public int? ScheduleID { get; set; }
    public string OrderStatus { get; set; } = string.Empty;
    public string Keyword { get; set; } = string.Empty;
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? SaleChannel { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class PartnerGetOrderTicketsRequest
{
    public int PartnerID { get; set; }
    public long OrderID { get; set; }
    public string Keyword { get; set; } = string.Empty;
    /// <summary>
    /// 0: chưa checkin
    /// 1: đã checkin
    /// </summary>
    public short? CheckInStatus { get; set; }

}

public class PartnerOrderTicketResponse
{
    public long TicketID { get; set; }
    public string TicketCode { get; set; } = string.Empty;
    public long ShowSeatID { get; set; }
    public string SeatName { get; set; } = string.Empty;
    public string SeatType { get; set; } = string.Empty;
    public string QRCodeHash { get; set; } = string.Empty;
    public short CheckInStatus { get; set; }
    public string? CheckInBy { get; set; } = string.Empty;
    public DateTime? CheckInTime { get; set; }
    public string EndUserName { get; set; } = string.Empty;
    public string EndUserPhone { get; set; } = string.Empty;
    public string EndUserEmail { get; set; } = string.Empty;
}

public class PartnerOrderDetailResponse
{
    public long OrderID { get; set; }
    public string MaDonVe { get; set; } = string.Empty;
    public DateTime ThoiGian { get; set; }
    public int ShowID { get; set; }
    public string ShowName { get; set; } = string.Empty;
    public int ScheduleId { get; set; }
    public DateTime LichDien { get; set; }
    public DateTime CheckInTime { get; set; }
    public long GiaTriDonHang { get; set; }
    public long ChietKhau { get; set; }
    public long ThanhTien { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public string LyDo { get; set; } = string.Empty;
    public string GhiChu { get; set; } = string.Empty;
    public DateTime? HoldExpiredAt { get; set; }
    public int SoLuongGhe { get; set; }
    public string KhachHang { get; set; } = string.Empty;
    public string EmailKhachHang { get; set; } = string.Empty;
    public string SdtKhachHang { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PartnerName { get; set; } = string.Empty;
    public string PartnerPhone { get; set; } = string.Empty;
    public string PartnerEmail { get; set; } = string.Empty;
    public string PathPDF { get; set; } = string.Empty;
    public string SeatJson { get; set; } = string.Empty;
}

public class PartnerGetOrderDetailRequest
{
    public int PartnerID { get; set; }
    public long OrderID { get; set; }
}

public class PartnerGetTicketSendHistoryRequest
{
    public long OrderID { get; set; }
    public int PartnerID { get; set; }
}

public class PartnerTicketSendHistoryResponse
{
    public long LogID { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string Recipient { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public string SentBy { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string FailReason { get; set; } = string.Empty;
    public string SeatList { get; set; } = string.Empty;
}

public class PartnerGetOrderHistoryRequest
{
    public int PartnerID { get; set; }
    public int? ShowID { get; set; }
    public int? ScheduleID { get; set; }
    public string OrderStatus { get; set; } = string.Empty;
    public string Keyword { get; set; } = string.Empty;
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
public class PartnerOrderHistoryResponse
{
    public long OrderID { get; set; }
    public string PaymentCode { get; set; } = string.Empty;
    public int ShowID { get; set; }
    public string ShowName { get; set; } = string.Empty;
    public int ScheduleId { get; set; }
    public DateTime ScheduleTime { get; set; }
    public DateTime OrderTime { get; set; }
    public long SubtotalAmount { get; set; }
    public long DiscountAmount { get; set; }
    public long TotalAmount { get; set; }
    public string OrderStatus { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public DateTime? HoldExpiredAt { get; set; }
    public int TotalTickets { get; set; }
}

public class PartnerSendTicketRequest
{
    public long OrderID { get; set; }
    public int PartnerID { get; set; }
    public string Channel { get; set; } = string.Empty;
    // EMAIL | ZALO | PDF
    public string Recipient { get; set; } = string.Empty;
    public string SentBy { get; set; } = string.Empty;
    public string? SeatList { get; set; } = string.Empty;
    public string SendStatus { get; set; } = "SENT";
    public string? FailReason { get; set; } = string.Empty;
}
public class PartnerSendTicketResponse : BaseActionResponse
{
    public long LogID { get; set; }
}
public class ShowDropdownResponse
{
    public int ShowID { get; set; }
    public string ShowCode { get; set; }
    public string ShowName { get; set; }
    public string Status { get; set; }
}

public class ShowScheduleDropdownResponse
{
    public int ScheduleId { get; set; }
    public int ShowID { get; set; }
    public string ShowName { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; }
}

public class RequestRefundRequest
{
    public int PartnerID { get; set; }
    public int OrderID { get; set; }
    public string Reason { get; set; }
}
public class RequestRefundResponse : BaseActionResponse
{
}
