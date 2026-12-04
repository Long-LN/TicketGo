using System.ComponentModel.DataAnnotations;
using Lib.Utils.Models;

namespace Model.Admin;

public class HallMetadataRequest : RequestData
{
    [Range(1, int.MaxValue)] public int HallId { get; set; }
    [Required, StringLength(200)] public string HallName { get; set; } = "";
    [StringLength(500)] public string? Note { get; set; }
    [StringLength(50)] public string? UpdatedBy { get; set; }
}
