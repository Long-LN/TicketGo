using System.ComponentModel.DataAnnotations;

namespace Model.Admin;

public class ContentMedia_RequestData
{
    [Required(ErrorMessage = "Thiếu đường dẫn ảnh.")]
    [StringLength(1000)]
    public string FullPath { get; set; } = string.Empty;
    [Required(ErrorMessage = "Thiếu thư mục ảnh.")]
    [RegularExpression("^(Banner|SiteService|BusinessSector)$", ErrorMessage = "Thư mục ảnh không hợp lệ.")]
    public string FilePath { get; set; } = string.Empty;
}

public sealed class ContentMediaActor_RequestData : ContentMedia_RequestData
{
    [Required(ErrorMessage = "Thiếu người thao tác.")]
    [StringLength(50, ErrorMessage = "Tên người thao tác không được vượt quá 50 ký tự.")]
    [RegularExpression(@"^[^\p{Cc}]+$", ErrorMessage = "Tên người thao tác không hợp lệ.")]
    public string Actor { get; set; } = string.Empty;
}
