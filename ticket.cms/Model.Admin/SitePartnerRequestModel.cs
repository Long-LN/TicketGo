using System.ComponentModel.DataAnnotations;
using Lib.Utils.Models;

namespace Model.Admin
{
    /// <summary>
    /// Dữ liệu gửi lên khi lấy danh sách đối tác tiêu biểu có phân trang
    /// </summary>
    public class SitePartnerGetList_RequestData : RequestData
    {
        /// <summary>
        /// Từ khóa tìm theo tên đối tác, để trống thì lấy tất cả
        /// </summary>
        public string? Keyword { get; set; }

        /// <summary>
        /// Lọc theo trạng thái, để trống thì lấy tất cả
        /// </summary>
        public string? Status { get; set; }

        /// <summary>
        /// Trang cần lấy, bắt đầu từ 1
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Số trang phải lớn hơn 0")]
        public int PageIndex { get; set; } = 1;

        /// <summary>
        /// Số dòng mỗi trang, tối đa 200
        /// </summary>
        [Range(1, 200, ErrorMessage = "Số dòng mỗi trang phải từ 1 đến 200")]
        public int PageSize { get; set; } = 50;
    }

    /// <summary>
    /// Dữ liệu gửi lên khi thêm mới một đối tác tiêu biểu
    /// </summary>
    public class SitePartnerInsert_RequestData : RequestData
    {
        /// <summary>
        /// Tên đối tác, bắt buộc, tối đa 200 ký tự
        /// </summary>
        [StringLength(200, ErrorMessage = "Tên đối tác tối đa 200 ký tự")]
        public string PartnerName { get; set; } = string.Empty;

        /// <summary>
        /// Đường dẫn logo trên S3, bắt buộc, phải nằm trong thư mục SitePartner
        /// </summary>
        public string? LogoUrl { get; set; }

        /// <summary>
        /// Website của đối tác (CMS hiện chưa nhập trường này)
        /// </summary>
        public string? WebsiteUrl { get; set; }

        /// <summary>
        /// Vị trí hiển thị trên trang chủ (1-100, không được trùng đối tác khác)
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Bạn chưa chọn vị trí")]
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Tài khoản CMS thực hiện thêm mới
        /// </summary>
        public string CreatedBy { get; set; } = string.Empty;
    }

    /// <summary>
    /// Dữ liệu gửi lên khi xem chi tiết một đối tác
    /// </summary>
    public class SitePartnerGetDetail_RequestData : RequestData
    {
        /// <summary>
        /// Mã đối tác cần xem
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Mã đối tác không hợp lệ")]
        public int PartnerID { get; set; }
    }

    /// <summary>
    /// Dữ liệu gửi lên khi sửa một đối tác tiêu biểu
    /// </summary>
    public class SitePartnerUpdate_RequestData : RequestData
    {
        /// <summary>
        /// Mã đối tác cần sửa
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Mã đối tác không hợp lệ")]
        public int PartnerID { get; set; }

        /// <summary>
        /// Tên đối tác, bắt buộc, tối đa 200 ký tự
        /// </summary>
        [StringLength(200, ErrorMessage = "Tên đối tác tối đa 200 ký tự")]
        public string? PartnerName { get; set; }

        /// <summary>
        /// Đường dẫn logo mới; gửi logo khác logo cũ thì logo cũ bị xóa khỏi S3 sau khi lưu
        /// </summary>
        public string? LogoUrl { get; set; }

        /// <summary>
        /// Website của đối tác (CMS hiện chưa nhập trường này)
        /// </summary>
        public string? WebsiteUrl { get; set; }

        /// <summary>
        /// Vị trí hiển thị mới (1-100, không được trùng đối tác khác)
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Bạn chưa chọn vị trí")]
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Tài khoản CMS thực hiện sửa
        /// </summary>
        public string UpdatedBy { get; set; } = string.Empty;
    }

    /// <summary>
    /// Dữ liệu gửi lên khi xóa một đối tác tiêu biểu
    /// </summary>
    public class SitePartnerDelete_RequestData : RequestData
    {
        /// <summary>
        /// Mã đối tác cần xóa
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Mã đối tác không hợp lệ")]
        public int PartnerID { get; set; }

        /// <summary>
        /// Tài khoản CMS thực hiện xóa
        /// </summary>
        public string DeletedBy { get; set; } = string.Empty;
    }
}
