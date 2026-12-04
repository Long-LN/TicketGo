namespace DataAccess.Ticket.DTO
{
    /// <summary>
    /// Một dòng năng lực đọc từ SP; tên property phải trùng y tên cột SP (MySQLHelper phân biệt hoa thường)
    /// </summary>
    public class CapabilityDto
    {
        /// <summary>
        /// Mã năng lực (cột CapabilityId)
        /// </summary>
        public int CapabilityId { get; set; }

        /// <summary>
        /// Vị trí hiển thị (1-10)
        /// </summary>
        public int? Position { get; set; }

        /// <summary>
        /// Đường dẫn ảnh đại diện lưu trong DB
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
        /// Thời điểm sửa gần nhất
        /// </summary>
        public DateTime? UpdatedDate { get; set; }

        /// <summary>
        /// Tài khoản sửa gần nhất
        /// </summary>
        public string? UpdatedBy { get; set; }
    }

    /// <summary>
    /// Kết quả SP lấy danh sách năng lực
    /// </summary>
    public class GetCapabilityListResponse : BaseActionResponse
    {
        /// <summary>
        /// Tổng số năng lực khớp điều kiện (tham số OUT p_TotalRecords)
        /// </summary>
        public int TotalRecords { get; set; }

        /// <summary>
        /// Danh sách năng lực của trang đang lấy
        /// </summary>
        public List<CapabilityDto> Capabilities { get; set; } = new();
    }

    /// <summary>
    /// Kết quả SP lấy một năng lực theo mã
    /// </summary>
    public class GetCapabilityByIdResponse : BaseActionResponse
    {
        /// <summary>
        /// Số bản ghi tìm thấy, 0 nghĩa là không có hoặc đã bị xóa
        /// </summary>
        public int TotalRecords { get; set; }

        /// <summary>
        /// Thông tin năng lực, null nếu không tìm thấy
        /// </summary>
        public CapabilityDto? CapabilityInfo { get; set; }
    }

    /// <summary>
    /// Kết quả SP thêm năng lực
    /// </summary>
    public class InsertCapabilityResponse : BaseActionResponse
    {
        /// <summary>
        /// Mã của năng lực vừa tạo (tham số OUT p_NewCapabilityId)
        /// </summary>
        public int NewCapabilityID { get; set; }
    }
}
