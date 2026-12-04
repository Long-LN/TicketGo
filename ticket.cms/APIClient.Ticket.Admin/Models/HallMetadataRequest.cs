using System.ComponentModel.DataAnnotations;

namespace APIClient.Ticket.Admin.Models;

public class HallMetadataRequest
{
    [Range(1, int.MaxValue)] public int HallId { get; set; }
    [Required, StringLength(200)] public string HallName { get; set; } = "";
    [StringLength(500)] public string? Note { get; set; }
    [StringLength(50)] public string? UpdatedBy { get; set; }
}
