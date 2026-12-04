namespace DataAccess.Ticket.DTO
{
    /// <summary>
    /// Một dòng đối tác đọc từ SP; tên property phải trùng y tên cột SP (MySQLHelper phân biệt hoa thường)
    /// </summary>
    public class SitePartnerDto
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
        /// Đường dẫn logo lưu trong DB
        /// </summary>
        public string? LogoUrl { get; set; }

        /// <summary>
        /// Website của đối tác
        /// </summary>
        public string? WebsiteUrl { get; set; }

        /// <summary>
        /// Vị trí hiển thị (1-100)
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
        /// Thời điểm sửa gần nhất
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Tài khoản sửa gần nhất
        /// </summary>
        public string? UpdatedBy { get; set; }
    }

    /// <summary>
    /// Kết quả SP lấy danh sách đối tác
    /// </summary>
    public class GetSitePartnerListResponse : BaseActionResponse
    {
        /// <summary>
        /// Tổng số đối tác khớp điều kiện (tham số OUT p_TotalRecords)
        /// </summary>
        public int TotalRecords { get; set; }

        /// <summary>
        /// Danh sách đối tác của trang đang lấy
        /// </summary>
        public List<SitePartnerDto> SitePartners { get; set; } = new();
    }

    /// <summary>
    /// Kết quả SP lấy một đối tác theo mã
    /// </summary>
    public class GetSitePartnerByIdResponse : BaseActionResponse
    {
        /// <summary>
        /// Số bản ghi tìm thấy, 0 nghĩa là không có hoặc đã bị xóa
        /// </summary>
        public int TotalRecords { get; set; }

        /// <summary>
        /// Thông tin đối tác, null nếu không tìm thấy
        /// </summary>
        public SitePartnerDto? SitePartnerInfo { get; set; }
    }

    /// <summary>
    /// Kết quả SP thêm đối tác
    /// </summary>
    public class InsertSitePartnerResponse : BaseActionResponse
    {
        /// <summary>
        /// Mã của đối tác vừa tạo (tham số OUT p_NewPartnerID)
        /// </summary>
        public int NewPartnerID { get; set; }
    }
}
