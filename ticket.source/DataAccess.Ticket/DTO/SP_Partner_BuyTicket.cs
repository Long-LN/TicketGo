using System.ComponentModel.DataAnnotations;

namespace DataAccess.Ticket.DTO;

public class GetHomeShowsResultResponse : BaseActionResponse
{
    public List<HomeShowsResultDto> Shows { get; set; } = new List<HomeShowsResultDto>();
}

public class GetUpcomingShowsResultResponse
{
    public List<UpcomingShowsResultDto> Shows { get; set; } = new List<UpcomingShowsResultDto>();
}
public class GetScheduleDetailResultResponse : BaseActionResponse
{
    public ScheduleDetailResultDto? ScheduleDetail { get; set; }
}
public class GetShowSeatMapResponse : BaseActionResponse
{
    public string BackgroundImageUrl { get; set; } = string.Empty;
    public List<ShowSeatMapDto> Seats { get; set; }
        = new List<ShowSeatMapDto>();
}
public class CalculateCartDiscountResponse : BaseActionResponse
{
    public long TotalDiscount { get; set; }
    public string? CalculatedSeatJson { get; set; }
    public List<CalculatedSeatDiscountDto> Seats { get; set; }
        = new List<CalculatedSeatDiscountDto>();
}
public class GetDebtLimitResponse
{
    public long LimitAmount { get; set; }
    public int? LimitID { get; set; }
}
public class CreateOrderResponse
{
    public long OrderID { get; set; }
    public string? PaymentCode { get; set; }
    public Guid OrderToken { get; set; }
    public long TotalAmount { get; set; }
    public long ResponseCode { get; set; }
    public string? ResponseMessage { get; set; } = "";
}
public class OrderConfirmResponse : BaseActionResponse
{
}
public class CancelHoldOrderResponse : BaseActionResponse
{
}
public class OrderUpdatePDFPathResponse : BaseActionResponse
{
}

public class HomeShowsResultDto
{
    public int ShowID { get; set; }
    public string? ShowCode { get; set; }
    public string? ShowName { get; set; }
    public string? ShortDescription { get; set; }
    public string? AvatarUrl { get; set; }
    public string? PosterUrl { get; set; }
    public string? ListCategoryName { get; set; }
    public int? AvailableSchedulesCount { get; set; }
    public int HasSpecialDiscount { get; set; }
    public DateTime NearestScheduleTime { get; set; }
    public int NearestScheduleId { get; set; }
    public long MinPrice { get; set; }
}

public class UpcomingShowsResultDto
{
    public int ShowID { get; set; }
    [StringLength(50)]
    public string ShowCode { get; set; }
    [StringLength(100)]
    public string ShowName { get; set; }
    [StringLength(500)]
    public string ShortDescription { get; set; }
    [StringLength(500)]
    public string PosterUrl { get; set; }
    [StringLength(500)]
    public string AvatarUrl { get; set; }
    public DateTime? ExpectedStartDate { get; set; }
    public DateTime? ExpectedEndDate { get; set; }
    [StringLength(20)]
    public string Status { get; set; }
}
public class ShowGalleryItem
{
    public int ImageID { get; set; }
    public string? ImageUrl { get; set; }
    public int DisplayOrder { get; set; }
}
public class ShowScheduleItem
{
    public int ScheduleId { get; set; }

    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }

    public DateTime? OpenSaleTime { get; set; }
    public DateTime? CloseSaleTime { get; set; }

    public string? Status { get; set; }

    public int AvailableSeats { get; set; }
    public int TotalSeats { get; set; }
}
public class ShowScheduleDetailModel
{
    public int ShowID { get; set; }
    public string? ShowName { get; set; }
    public string? Description { get; set; }
    public string? ShortDescription { get; set; }
    public int? Duration { get; set; }

    public string? PosterUrl { get; set; }
    public string? AvatarUrl { get; set; }
    public string? TrailerUrl { get; set; }

    public string? Director { get; set; }
    public string? Performers { get; set; }

    public string? Status { get; set; }

    public DateTime? ExpectedStartDate { get; set; }
    public DateTime? ExpectedEndDate { get; set; }

    // JSON raw
    public string? GalleryJson { get; set; }
    public string? SchedulesJson { get; set; }

    // parsed object
    public List<ShowGalleryItem> Gallery { get; set; }
    public List<ShowScheduleItem> Schedules { get; set; }
}

public class ScheduleDetailResultDto
{
    public int ScheduleId { get; set; }
    public int ShowID { get; set; }
    [StringLength(100)]
    public string ShowName { get; set; }
    [StringLength(2147483647)]
    public string ShowDescription { get; set; }
    public int Duration { get; set; }
    [StringLength(500)]
    public string PosterUrl { get; set; }
    [StringLength(500)]
    public string AvatarUrl { get; set; }
    public int HallId { get; set; }
    [StringLength(200)]
    public string HallName { get; set; }
    public int Capacity { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    [StringLength(20)]
    public string Status { get; set; }
    public int? AvailableSeats { get; set; }
    public int? SoldSeats { get; set; }
    public long? MinPrice { get; set; }
    public DateTime CheckInTime { get; set; }
    public DateTime CheckInEndTime { get; set; }
    public DateTime OpenSaleTime { get; set; }
    public DateTime? CloseSaleTime { get; set; }
}
public class ShowSeatMapDto
{
    public int SeatID { get; set; }
    public long? ShowSeatID { get; set; }
    public string? RowName { get; set; }
    public int SeatNumber { get; set; }
    public string? SeatType { get; set; }
    public string? Color { get; set; }
    public long CurrentPrice { get; set; }
    public string? SeatStatus { get; set; }
    // UI Render
    public string? HtmlCssClass { get; set; }
    public int? GridRow { get; set; }
    public int? GridColumn { get; set; }
    public decimal? Pos_X { get; set; }
    public decimal? Pos_Y { get; set; }
    public decimal? Width { get; set; }
    public decimal? Height { get; set; }
}
public class CalculateCartSeatRequest
{
    public long? ShowSeatID { get; set; }
    public long Price { get; set; }
    public string? SeatType { get; set; }
    public int HallId { get; set; }
}
public class CalculatedSeatDiscountDto
{
    public long ShowSeatID { get; set; }
    public long Price { get; set; }
    public long Discount { get; set; }
}
public class CreateOrderRequest
{
    public int ScheduleId { get; set; }
    public long? CustomerID { get; set; }
    public int? PartnerID { get; set; }
    /// JSON: [101,102,103]
    public string? SeatJson { get; set; }
    /// JSON Item
    public string? ItemJson { get; set; }
    public long? TotalAmount { get; set; }
    public string? BookingType { get; set; } = "B2C";
    public string? PaymentMethod { get; set; }
    public string? VoucherCode { get; set; }
    public bool IsB2BHold { get; set; }
    public string? PartnerNote { get; set; }
    public string? BuyerName { get; set; }
    public string? BuyerPhone { get; set; }
    public string? BuyerEmail { get; set; }
    public string? AffiliateCode { get; set; }
}
public class ScheduleCalendarDateDto
{
    public DateTime PerformDate { get; set; }
    public int ScheduleCount { get; set; }
}
public class ScheduleCalendarDetailDto
{
    public int ScheduleId { get; set; }
    public int ShowID { get; set; }
    public string ShowName { get; set; }
    public string PosterUrl { get; set; }
    public string AvatarUrl { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public DateTime? OpenSaleTime { get; set; }
    public DateTime? CloseSaleTime { get; set; }
    public int AvailableSeats { get; set; }
    public long? MinPrice { get; set; }
}
public class GetScheduleCalendarResponse : BaseActionResponse
{
    public List<ScheduleCalendarDateDto> CalendarDates { get; set; } = new();
    public List<ScheduleCalendarDetailDto> Schedules { get; set; } = new();
}
public class OrderUpdatePDFPathRequest
{
    public long OrderID { get; set; }
    public string PathPDF { get; set; }
}
