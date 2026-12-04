using System.ComponentModel.DataAnnotations;
using Lib.Utils.Models;

namespace Model.Admin
{
    /// <summary>
    /// Dữ liệu gửi lên khi lấy danh sách năng lực, chứng chỉ có phân trang
    /// </summary>
    public class CapabilityGetList_RequestData : RequestData
    {
        /// <summary>
        /// Từ khóa tìm theo tiêu đề, để trống thì lấy tất cả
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
    /// Dữ liệu gửi lên khi thêm mới một năng lực, chứng chỉ
    /// </summary>
    public class CapabilityInsert_RequestData : RequestData
    {
        /// <summary>
        /// Vị trí hiển thị trên trang chủ (1-10, không được trùng năng lực khác)
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Bạn chưa chọn vị trí")]
        public int Position { get; set; }

        /// <summary>
        /// Đường dẫn ảnh đại diện trên S3, phải nằm trong thư mục Capability; để trống nếu không có ảnh
        /// </summary>
        public string? Icon { get; set; }

        /// <summary>
        /// Tiêu đề năng lực, bắt buộc, tối đa 200 ký tự
        /// </summary>
        [StringLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự")]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Nội dung mô tả, tối đa 2000 ký tự
        /// </summary>
        [StringLength(2000, ErrorMessage = "Nội dung tối đa 2000 ký tự")]
        public string? Description { get; set; }

        /// <summary>
        /// Link khi bấm vào khối năng lực, chỉ nhận https:// hoặc đường dẫn bắt đầu bằng /
        /// </summary>
        [StringLength(500, ErrorMessage = "Link CTA tối đa 500 ký tự")]
        public string? LinkCta { get; set; }

        /// <summary>
        /// Tài khoản CMS thực hiện thêm mới
        /// </summary>
        public string CreatedBy { get; set; } = string.Empty;
    }

    /// <summary>
    /// Dữ liệu gửi lên khi xem chi tiết một năng lực
    /// </summary>
    public class CapabilityGetDetail_RequestData : RequestData
    {
        /// <summary>
        /// Mã năng lực cần xem
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Mã năng lực không hợp lệ")]
        public int CapabilityID { get; set; }
    }

    /// <summary>
    /// Dữ liệu gửi lên khi sửa một năng lực, chứng chỉ
    /// </summary>
    public class CapabilityUpdate_RequestData : RequestData
    {
        /// <summary>
        /// Mã năng lực cần sửa
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Mã năng lực không hợp lệ")]
        public int CapabilityID { get; set; }

        /// <summary>
        /// Vị trí hiển thị mới (1-10, không được trùng năng lực khác)
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Bạn chưa chọn vị trí")]
        public int Position { get; set; }

        /// <summary>
        /// Đường dẫn ảnh đại diện mới; gửi ảnh khác ảnh cũ thì ảnh cũ bị xóa khỏi S3 sau khi lưu
        /// </summary>
        public string? Icon { get; set; }

        /// <summary>
        /// Tiêu đề năng lực, bắt buộc, tối đa 200 ký tự
        /// </summary>
        [StringLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự")]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Nội dung mô tả, gửi chuỗi rỗng để xóa trắng
        /// </summary>
        [StringLength(2000, ErrorMessage = "Nội dung tối đa 2000 ký tự")]
        public string? Description { get; set; }

        /// <summary>
        /// Link khi bấm vào khối năng lực, gửi chuỗi rỗng để xóa link
        /// </summary>
        [StringLength(500, ErrorMessage = "Link CTA tối đa 500 ký tự")]
        public string? LinkCta { get; set; }

        /// <summary>
        /// Tài khoản CMS thực hiện sửa
        /// </summary>
        public string UpdatedBy { get; set; } = string.Empty;
    }

    /// <summary>
    /// Dữ liệu gửi lên khi xóa một năng lực
    /// </summary>
    public class CapabilityDelete_RequestData : RequestData
    {
        /// <summary>
        /// Mã năng lực cần xóa
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Mã năng lực không hợp lệ")]
        public int CapabilityID { get; set; }

        /// <summary>
        /// Tài khoản CMS thực hiện xóa
        /// </summary>
        public string DeletedBy { get; set; } = string.Empty;
    }
}
