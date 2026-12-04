using System.ComponentModel.DataAnnotations;

namespace CMS.Models;

public sealed class ContentMediaRecoveryRequest
{
    [Required(ErrorMessage = "Thiếu thư mục ảnh.")]
    [StringLength(50, ErrorMessage = "Thư mục ảnh không hợp lệ.")]
    public string FilePath { get; set; } = string.Empty;

    [Required(ErrorMessage = "Thiếu biên nhận tải ảnh.")]
    [StringLength(8192, ErrorMessage = "Biên nhận tải ảnh không hợp lệ.")]
    public string Receipt { get; set; } = string.Empty;
}
