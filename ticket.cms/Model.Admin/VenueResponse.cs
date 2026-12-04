using System;
using System.Collections.Generic;
namespace Model.Admin;
public class VenueInfo
{
    public int VenueID { get; set; }
    public string VenueName { get; set; } = "";
    public string VenueAddr { get; set; } = "";
    public string Status { get; set; } = "";
    public string StatusText { get; set; } = "";
    public string? Note { get; set; }
    public long TotalHalls { get; set; }
    public object? TotalHallsLabel { get; set; }
    public string? HallNames { get; set; }
    /// <summary>
    /// Gợi ý khả năng xóa từ nguồn dữ liệu; thao tác xóa vẫn kiểm tra điều kiện riêng.
    /// </summary>
    public object? CanDelete { get; set; }
    public DateTime CreatedDate { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime LastModifiedAt { get; set; }
    public string? LastModifiedBy { get; set; }
    public int TotalRecords { get; set; }
}
public class VenueHall
{
    public int HallId { get; set; }
    public string HallName { get; set; } = "";
    public int Capacity { get; set; }
    public string? Scale { get; set; }
    public string Status { get; set; } = "";
    public string? BackgroundImageUrl { get; set; }
    public string? Note { get; set; }
    public long? TotalSeats { get; set; }
}
public class VenueListResponse
{
    public List<VenueInfo> Venues { get; set; } = new();
    public int TotalRecords { get; set; }
}
public class VenueDetailResponse
{
    public VenueInfo? Venue { get; set; }
    public List<VenueHall> Halls { get; set; } = new();
}
public class VenueSaveResponse
{
    /// <summary>
    /// Mã địa điểm sau khi lưu, có thể là mã đã có khi chỉnh sửa.
    /// </summary>
    public int NewVenueID { get; set; }
}
public class VenueDropdownItem
{
    public int VenueID { get; set; }
    public string VenueName { get; set; } = "";
    public string VenueAddr { get; set; } = "";
    public string Status { get; set; } = "";
    public long TotalHalls { get; set; }
}
