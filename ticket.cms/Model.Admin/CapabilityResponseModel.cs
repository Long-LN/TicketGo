namespace Model.Admin
{
    /// <summary>
    /// Một dòng năng lực trong danh sách trả về cho CMS
    /// </summary>
    public class CapabilityGeneralInfo
    {
        /// <summary>
        /// Mã năng lực
        /// </summary>
        public int CapabilityID { get; set; }

        /// <summary>
        /// Vị trí hiển thị trên trang chủ (1-10)
        /// </summary>
        public int? Position { get; set; }

        /// <summary>
        /// Đường dẫn đầy đủ của ảnh đại diện, rỗng nếu chưa có ảnh
        /// </summary>
        public string? Icon { get; set; }

        /// <summary>
        /// Tiêu đề năng lực
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Nội dung mô tả
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Link khi bấm vào khối năng lực
        /// </summary>
        public string? LinkCta { get; set; }

        /// <summary>
        /// Trạng thái hiển thị của bản ghi
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Thời điểm tạo
        /// </summary>
        public DateTime CreatedDate { get; set; }

        /// <summary>
        /// Tài khoản đã tạo
        /// </summary>
        public string CreatedBy { get; set; } = string.Empty;

        /// <summary>
        /// Thời điểm sửa gần nhất, rỗng nếu chưa sửa lần nào
        /// </summary>
        public DateTime? UpdatedDate { get; set; }

        /// <summary>
        /// Tài khoản sửa gần nhất
        /// </summary>
        public string? UpdatedBy { get; set; }
    }

    /// <summary>
    /// Thông tin chi tiết một năng lực, dùng để điền form Sửa
    /// </summary>
    public class CapabilityInfo
    {
        /// <summary>
        /// Mã năng lực
        /// </summary>
        public int CapabilityID { get; set; }

        /// <summary>
        /// Vị trí hiển thị trên trang chủ (1-10)
        /// </summary>
        public int? Position { get; set; }

        /// <summary>
        /// Đường dẫn đầy đủ của ảnh đại diện, rỗng nếu chưa có ảnh
        /// </summary>
        public string? Icon { get; set; }

        /// <summary>
        /// Tiêu đề năng lực
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Nội dung mô tả
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Link khi bấm vào khối năng lực
        /// </summary>
        public string? LinkCta { get; set; }

        /// <summary>
        /// Trạng thái hiển thị của bản ghi
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Thời điểm tạo
        /// </summary>
        public DateTime CreatedDate { get; set; }

        /// <summary>
        /// Tài khoản đã tạo
        /// </summary>
        public string CreatedBy { get; set; } = string.Empty;

        /// <summary>
        /// Thời điểm sửa gần nhất, rỗng nếu chưa sửa lần nào
        /// </summary>
        public DateTime? UpdatedDate { get; set; }

        /// <summary>
        /// Tài khoản sửa gần nhất
        /// </summary>
        public string? UpdatedBy { get; set; }
    }

    /// <summary>
    /// Kết quả lấy danh sách năng lực
    /// </summary>
    public class CapabilityGetList_ResponseData
    {
        /// <summary>
        /// Tổng số năng lực khớp điều kiện (không tính phân trang)
        /// </summary>
        public int TotalRecords { get; set; }

        /// <summary>
        /// Danh sách năng lực của trang đang lấy
        /// </summary>
        public List<CapabilityGeneralInfo> Capabilities { get; set; } = new();
    }

    /// <summary>
    /// Kết quả xem chi tiết một năng lực
    /// </summary>
    public class CapabilityGetDetail_ResponseData
    {
        /// <summary>
        /// Thông tin năng lực, rỗng nếu không tìm thấy hoặc đã bị xóa
        /// </summary>
        public CapabilityInfo? CapabilityInfo { get; set; }
    }

    /// <summary>
    /// Kết quả thêm mới năng lực
    /// </summary>
    public class CapabilityInsert_ResponseData
    {
        /// <summary>
        /// Mã của năng lực vừa tạo
        /// </summary>
        public int NewCapabilityID { get; set; }
    }
}
