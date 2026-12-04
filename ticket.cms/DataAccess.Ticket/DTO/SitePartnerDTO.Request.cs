namespace DataAccess.Ticket.DTO
{
    /// <summary>
    /// Tham số gọi SP CMS_SP_SitePartner_GetList để lấy danh sách đối tác tiêu biểu
    /// </summary>
    public class GetSitePartnerListRequest
    {
        /// <summary>
        /// Từ khóa tìm theo tên đối tác, null thì lấy tất cả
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
    /// Tham số gọi SP CMS_SP_SitePartner_Insert để thêm đối tác
    /// </summary>
    public class InsertSitePartnerRequest
    {
        /// <summary>
        /// Tên đối tác
        /// </summary>
        public string PartnerName { get; set; } = string.Empty;

        /// <summary>
        /// Đường dẫn logo đã chuẩn hóa (SP bắt buộc phải có)
        /// </summary>
        public string? LogoUrl { get; set; }

        /// <summary>
        /// Website của đối tác, null nếu không có
        /// </summary>
        public string? WebsiteUrl { get; set; }

        /// <summary>
        /// Vị trí hiển thị (1-100, SP chặn trùng)
        /// </summary>
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Tài khoản CMS thực hiện thêm mới
        /// </summary>
        public string CreatedBy { get; set; } = string.Empty;
    }

    /// <summary>
    /// Tham số gọi SP CMS_SP_SitePartner_GetByID để lấy một đối tác
    /// </summary>
    public class GetSitePartnerByIdRequest
    {
        /// <summary>
        /// Mã đối tác cần lấy
        /// </summary>
        public int PartnerID { get; set; }
    }

    /// <summary>
    /// Tham số gọi SP CMS_SP_SitePartner_Update để sửa đối tác
    /// </summary>
    public class UpdateSitePartnerRequest
    {
        /// <summary>
        /// Mã đối tác cần sửa
        /// </summary>
        public int PartnerID { get; set; }

        /// <summary>
        /// Tên đối tác mới
        /// </summary>
        public string? PartnerName { get; set; }

        /// <summary>
        /// Đường dẫn logo mới; null thì SP giữ logo cũ
        /// </summary>
        public string? LogoUrl { get; set; }

        /// <summary>
        /// Website của đối tác
        /// </summary>
        public string? WebsiteUrl { get; set; }

        /// <summary>
        /// Vị trí hiển thị mới (1-100, SP chặn trùng)
        /// </summary>
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Tài khoản CMS thực hiện sửa
        /// </summary>
        public string UpdatedBy { get; set; } = string.Empty;
    }

    /// <summary>
    /// Tham số gọi SP CMS_SP_SitePartner_Delete để xóa mềm đối tác
    /// </summary>
    public class DeleteSitePartnerRequest
    {
        /// <summary>
        /// Mã đối tác cần xóa
        /// </summary>
        public int PartnerID { get; set; }

        /// <summary>
        /// Tài khoản CMS thực hiện xóa
        /// </summary>
        public string DeletedBy { get; set; } = string.Empty;
    }
}
