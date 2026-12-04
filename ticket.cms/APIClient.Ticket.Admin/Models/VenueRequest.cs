using System;
using System.ComponentModel.DataAnnotations;
namespace APIClient.Ticket.Admin.Models;
public class VenueListRequest
{
    [StringLength(200)] public string? Keyword { get; set; }
    public string? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    [Range(1, int.MaxValue)] public int PageIndex { get; set; } = 1;
    [Range(1, int.MaxValue)] public int PageSize { get; set; } = 10;
}
public class VenueSaveRequest
{
    [Range(0, int.MaxValue)] public int VenueID { get; set; }
    [Required, StringLength(200)] public string VenueName { get; set; } = "";
    [Required, StringLength(300)] public string VenueAddr { get; set; } = "";
    [Required, RegularExpression("^(ACTIVE|PAUSED|INACTIVE)$")] public string Status { get; set; } = "ACTIVE";
    [StringLength(50)] public string? UpdatedBy { get; set; }
}
public class VenueIdRequest
{
    [Range(1, int.MaxValue)] public int VenueID { get; set; }
    [StringLength(50)] public string? UpdatedBy { get; set; }
}
