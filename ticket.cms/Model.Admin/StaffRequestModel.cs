using System.ComponentModel.DataAnnotations;
using Lib.Utils.Models;

namespace Model.Admin
{
    public class StaffGetList_RequestData : RequestData
    {
        public string? Keyword { get; set; }
        public string? Status { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số trang phải lớn hơn 0")]
        public int PageIndex { get; set; } = 1;

        [Range(1, 200, ErrorMessage = "Số dòng mỗi trang phải từ 1 đến 200")]
        public int PageSize { get; set; } = 50;
    }

    public class StaffInsert_RequestData : RequestData
    {
        [StringLength(100, ErrorMessage = "Họ và tên tối đa 100 ký tự")]
        public string FullName { get; set; } = string.Empty;
        [StringLength(100, ErrorMessage = "Chức vụ tối đa 100 ký tự")]
        public string Title { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Bạn chưa chọn vị trí")]
        public int DisplayOrder { get; set; }

        public string? AvatarUrl { get; set; }
        [StringLength(2000, ErrorMessage = "Thông tin / tiểu sử tối đa 2000 ký tự")]
        public string? Description { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
    }

    public class StaffGetDetail_RequestData : RequestData
    {
        [Range(1, int.MaxValue, ErrorMessage = "Mã nhân sự không hợp lệ")]
        public int StaffID { get; set; }
    }

    public class StaffUpdate_RequestData : RequestData
    {
        [Range(1, int.MaxValue, ErrorMessage = "Mã nhân sự không hợp lệ")]
        public int StaffID { get; set; }

        [StringLength(100, ErrorMessage = "Họ và tên tối đa 100 ký tự")]
        public string? FullName { get; set; }
        [StringLength(100, ErrorMessage = "Chức vụ tối đa 100 ký tự")]
        public string? Title { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Bạn chưa chọn vị trí")]
        public int DisplayOrder { get; set; }

        public string? AvatarUrl { get; set; }
        [StringLength(2000, ErrorMessage = "Thông tin / tiểu sử tối đa 2000 ký tự")]
        public string? Description { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
    }

    public class StaffDelete_RequestData : RequestData
    {
        [Range(1, int.MaxValue, ErrorMessage = "Mã nhân sự không hợp lệ")]
        public int StaffID { get; set; }

        public string DeletedBy { get; set; } = string.Empty;
    }
}
