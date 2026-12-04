using System.ComponentModel.DataAnnotations;

namespace Model.HomePage
{
    public class GlobalSearchRequestData
    {
        [Required(ErrorMessage = "Vui lòng nhập từ khóa tìm kiếm.")]
        [StringLength(200, ErrorMessage = "Từ khóa tìm kiếm không được vượt quá 200 ký tự.")]
        public string Keyword { get; set; } = "";

        [Range(1, 50, ErrorMessage = "Giới hạn mỗi nhóm phải từ 1 đến 50.")]
        public int LimitPerType { get; set; } = 5;

        [RegularExpression("(?i)^(ALL|SHOW|VIDEO|NEWS|SERVICE)$", ErrorMessage = "Nhóm tìm kiếm không hợp lệ.")]
        public string? Type { get; set; } = "ALL";
    }

    public class GlobalSearchItemModel
    {
        public string EntityType { get; set; } = "";
        public string EntityTypeName { get; set; } = "";
        public int EntityId { get; set; }
        public string Title { get; set; } = "";
        public string? SubTitle { get; set; }
        public string? ImageUrl { get; set; }
        public string? DetailUrl { get; set; }
        public string? ExtraInfo { get; set; }
        public string? HighlightText { get; set; }
        public int OrderWeight { get; set; }
    }

    public class GlobalSearchResponseModel
    {
        public List<GlobalSearchItemModel> Items { get; set; } = new();
        public int TotalMatches { get; set; }
    }
}
