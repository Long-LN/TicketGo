using Newtonsoft.Json;

namespace CMS.Models
{
    public class SaveShowModel
    {
        public int ShowID { get; set; }
        public string? ShowCode { get; set; }
        public string ShowName { get; set; }
        public string? SubTitle { get; set; }
        public string? Producer { get; set; }
        public string? SuitableVenue { get; set; }
        public string? WorkOrigin { get; set; }
        /// <summary>
        /// Cho biết form đã gửi phần thông tin bổ sung; khi sửa, phần không gửi được giữ nguyên.
        /// </summary>
        public bool DetailsSubmitted { get; set; }
        public List<ShowCoreValue>? CoreValues { get; set; }
        public List<ShowRole>? Roles { get; set; }
        /// <summary>
        /// Cho biết cần thay thế danh sách giá trị cốt lõi khi sửa show.
        /// </summary>
        public bool CoreValuesChanged { get; set; }
        /// <summary>
        /// Cho biết cần thay thế danh sách vai trò khi sửa show.
        /// </summary>
        public bool RolesChanged { get; set; }
        /// <summary>
        /// Cho biết bộ sưu tập ảnh đã thay đổi, kể cả khi xóa hết ảnh cũ.
        /// </summary>
        public bool GalleryChanged { get; set; }
        public string? ShortDescription { get; set; }
        /// <summary>Nội dung HTML được làm sạch khi lưu, không hỗ trợ ảnh nhúng.</summary>
        public string? Description { get; set; }
        public string? Director { get; set; }
        public string? Performers { get; set; }
        public string? Audience { get; set; }
        public string? AvatarUrl { get; set; }
        public string? PosterUrl { get; set; }
        public string? TrailerUrl { get; set; }
        public IFormFile? AvatarImage { get; set; }
        public IFormFile? PosterImage { get; set; }
        public IEnumerable<IFormFile>? PostersImage { get; set; }
        public string? Status { get; set; }
        public List<int>? CategoryIdsJson { get; set; } = new List<int>();
        /// <summary>
        /// Form gửi false khi chưa sửa thể loại để giữ nguyên liên kết đã lưu, kể cả mã cũ.
        /// Null giữ cách xử lý của các lời gọi CMS chưa gửi cờ này.
        /// </summary>
        public bool? CategoriesChanged { get; set; }
        /// <summary>
        /// Các URL ảnh giữ lại trong bộ sưu tập, được ghép với URL ảnh tải mới trước khi lưu.
        /// </summary>
        public List<string>? GalleryUrlsJson { get; set; }
    }

    /// <summary>
    /// Một giá trị cốt lõi của show, gồm nội dung và biểu tượng minh họa.
    /// </summary>
    public class ShowCoreValue
    {
        [JsonProperty("text")]
        public string? Text { get; set; }
        [JsonProperty("icon")]
        public string? Icon { get; set; }
    }

    /// <summary>
    /// Một mục vai trò trong nội dung show, gồm tiêu đề, nội dung và biểu tượng.
    /// </summary>
    public class ShowRole
    {
        [JsonProperty("icon")]
        public string? Icon { get; set; }
        [JsonProperty("title")]
        public string? Title { get; set; }
        [JsonProperty("content")]
        public string? Content { get; set; }
    }
}
