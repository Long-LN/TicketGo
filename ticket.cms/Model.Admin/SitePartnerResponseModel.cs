namespace Model.Admin
{
    /// <summary>
    /// Một dòng đối tác tiêu biểu trong danh sách trả về cho CMS
    /// </summary>
    public class SitePartnerGeneralInfo
    {
        /// <summary>
        /// Mã đối tác
        /// </summary>
        public int PartnerID { get; set; }

        /// <summary>
        /// Tên đối tác
        /// </summary>
        public string PartnerName { get; set; } = string.Empty;

        /// <summary>
        /// Đường dẫn đầy đủ của logo
        /// </summary>
        public string? LogoUrl { get; set; }

        /// <summary>
        /// Website của đối tác
        /// </summary>
        public string? WebsiteUrl { get; set; }

        /// <summary>
        /// Vị trí hiển thị trên trang chủ (1-100)
        /// </summary>
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Trạng thái hiển thị của bản ghi
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Thời điểm tạo
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Tài khoản đã tạo
        /// </summary>
        public string? CreatedBy { get; set; }

        /// <summary>
        /// Thời điểm sửa gần nhất, rỗng nếu chưa sửa lần nào
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Tài khoản sửa gần nhất
        /// </summary>
        public string? UpdatedBy { get; set; }
    }

    /// <summary>
    /// Thông tin chi tiết một đối tác, dùng để điền form Sửa
    /// </summary>
    public class SitePartnerInfo
    {
        /// <summary>
        /// Mã đối tác
        /// </summary>
        public int PartnerID { get; set; }

        /// <summary>
        /// Tên đối tác
        /// </summary>
        public string PartnerName { get; set; } = string.Empty;

        /// <summary>
        /// Đường dẫn đầy đủ của logo
        /// </summary>
        public string? LogoUrl { get; set; }

        /// <summary>
        /// Website của đối tác
        /// </summary>
        public string? WebsiteUrl { get; set; }

        /// <summary>
        /// Vị trí hiển thị trên trang chủ (1-100)
        /// </summary>
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Trạng thái hiển thị của bản ghi
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Thời điểm tạo
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Tài khoản đã tạo
        /// </summary>
        public string? CreatedBy { get; set; }

        /// <summary>
        /// Thời điểm sửa gần nhất, rỗng nếu chưa sửa lần nào
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Tài khoản sửa gần nhất
        /// </summary>
        public string? UpdatedBy { get; set; }
    }

    /// <summary>
    /// Kết quả lấy danh sách đối tác tiêu biểu
    /// </summary>
    public class SitePartnerGetList_ResponseData
    {
        /// <summary>
        /// Tổng số đối tác khớp điều kiện (không tính phân trang)
        /// </summary>
        public int TotalRecords { get; set; }

        /// <summary>
        /// Danh sách đối tác của trang đang lấy
        /// </summary>
        public List<SitePartnerGeneralInfo> SitePartners { get; set; } = new();
    }

    /// <summary>
    /// Kết quả xem chi tiết một đối tác
    /// </summary>
    public class SitePartnerGetDetail_ResponseData
    {
        /// <summary>
        /// Thông tin đối tác, rỗng nếu không tìm thấy hoặc đã bị xóa
        /// </summary>
        public SitePartnerInfo? SitePartnerInfo { get; set; }
    }

    /// <summary>
    /// Kết quả thêm mới đối tác
    /// </summary>
    public class SitePartnerInsert_ResponseData
    {
        /// <summary>
        /// Mã của đối tác vừa tạo
        /// </summary>
        public int NewPartnerID { get; set; }
    }
}
