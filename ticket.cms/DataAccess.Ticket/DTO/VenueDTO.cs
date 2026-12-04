using System;
using System.Collections.Generic;
namespace DataAccess.Ticket.DTO;
public class VenueDto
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
    public object? CanDelete { get; set; }
    public DateTime CreatedDate { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime LastModifiedAt { get; set; }
    public string? LastModifiedBy { get; set; }
    public int TotalRecords { get; set; }
}
public class VenueHallDto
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
public class VenueQuery
{
    public string? Keyword { get; set; }
    public string? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int PageIndex { get; set; }
    public int PageSize { get; set; }
}
public class VenueSaveData
{
    public int VenueID { get; set; }
    public string VenueName { get; set; } = "";
    public string VenueAddr { get; set; } = "";
    public string Status { get; set; } = "";
    public string? Note { get; set; }
    public string? UpdatedBy { get; set; }
}
public class VenueResult
{
    public int ResponseCode { get; set; }
    public string ResponseMessage { get; set; } = "";
    public int NewVenueID { get; set; }
    public int TotalRecords { get; set; }
    public List<VenueDto> Venues { get; set; } = new();
    public List<VenueHallDto> Halls { get; set; } = new();
}
