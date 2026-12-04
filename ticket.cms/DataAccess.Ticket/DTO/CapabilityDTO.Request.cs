namespace DataAccess.Ticket.DTO
{
    /// <summary>
    /// Tham số gọi SP CMS_SP_SiteCapability_GetList để lấy danh sách năng lực
    /// </summary>
    public class GetCapabilityListRequest
    {
        /// <summary>
        /// Từ khóa tìm theo tiêu đề, null thì lấy tất cả
        /// </summary>
        public string? Keyword { get; set; }

        /// <summary>
        /// Lọc theo trạng thái, null thì lấy tất cả
        /// </summary>
        public string? Status { get; set; }

        /// <summary>
        /// Trang cần lấy, bắt đầu từ 1
        /// </summary>
        public int PageIndex { get; set; } = 1;

        /// <summary>
        /// Số dòng mỗi trang
        /// </summary>
        public int PageSize { get; set; } = 50;
    }

    /// <summary>
    /// Tham số gọi SP CMS_SP_SiteCapability_Insert để thêm năng lực
    /// </summary>
    public class InsertCapabilityRequest
    {
        /// <summary>
        /// Vị trí hiển thị (1-10, SP chặn trùng)
        /// </summary>
        public int Position { get; set; }

        /// <summary>
        /// Đường dẫn ảnh đại diện đã chuẩn hóa, null nếu không có ảnh
        /// </summary>
        public string? Icon { get; set; }

        /// <summary>
        /// Tiêu đề năng lực
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Nội dung mô tả đã lọc HTML nguy hiểm, null nếu bỏ trống
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Link khi bấm vào khối năng lực, null nếu bỏ trống
        /// </summary>
        public string? LinkCta { get; set; }

        /// <summary>
        /// Tài khoản CMS thực hiện thêm mới
        /// </summary>
        public string CreatedBy { get; set; } = string.Empty;
    }

    /// <summary>
    /// Tham số gọi SP CMS_SP_SiteCapability_GetById để lấy một năng lực
    /// </summary>
    public class GetCapabilityByIdRequest
    {
        /// <summary>
        /// Mã năng lực cần lấy
        /// </summary>
        public int CapabilityID { get; set; }
    }

    /// <summary>
    /// Tham số gọi SP CMS_SP_SiteCapability_Update để sửa năng lực
    /// </summary>
    public class UpdateCapabilityRequest
    {
        /// <summary>
        /// Mã năng lực cần sửa
        /// </summary>
        public int CapabilityID { get; set; }

        /// <summary>
        /// Vị trí hiển thị mới (1-10, SP chặn trùng)
        /// </summary>
        public int Position { get; set; }

        /// <summary>
        /// Đường dẫn ảnh đại diện mới; null thì SP giữ ảnh cũ
        /// </summary>
        public string? Icon { get; set; }

        /// <summary>
        /// Tiêu đề năng lực
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Nội dung mô tả; chuỗi rỗng để xóa trắng
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Link khi bấm vào khối năng lực; chuỗi rỗng để xóa link
        /// </summary>
        public string? LinkCta { get; set; }

        /// <summary>
        /// Tài khoản CMS thực hiện sửa
        /// </summary>
        public string UpdatedBy { get; set; } = string.Empty;
    }

    /// <summary>
    /// Tham số gọi SP CMS_SP_SiteCapability_Delete để xóa mềm năng lực
    /// </summary>
    public class DeleteCapabilityRequest
    {
        /// <summary>
        /// Mã năng lực cần xóa
        /// </summary>
        public int CapabilityID { get; set; }

        /// <summary>
        /// Tài khoản CMS thực hiện xóa
        /// </summary>
        public string DeletedBy { get; set; } = string.Empty;
    }
}
