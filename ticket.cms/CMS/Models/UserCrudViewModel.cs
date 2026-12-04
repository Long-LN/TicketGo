using System.ComponentModel.DataAnnotations;

namespace CMS.Models
{
 public class ManageUserListViewModel
 {
  public string Keyword { get; set; } = string.Empty;
  public int? UserStatus { get; set; }
  public DateTime? FromDate { get; set; }
  public DateTime? ToDate { get; set; }
  public int PageIndex { get; set; } = 1;
  public int PageSize { get; set; } = 10;
  public int TotalRecords { get; set; }
  public List<ManageUserItemViewModel> Users { get; set; } = new List<ManageUserItemViewModel>();
 }

 public class ManageUserItemViewModel
 {
  public int UserId { get; set; }
  public string Fullname { get; set; } = string.Empty;
  public string Email { get; set; } = string.Empty;
  public string Phone { get; set; } = string.Empty;
  public DateTime? DoB { get; set; }
  public byte? Gender { get; set; }
  public string GenderName { get; set; } = string.Empty;
  public int? UserStatus { get; set; }
  public string StatusCode { get; set; } = string.Empty;
  public string StatusName { get; set; } = string.Empty;
  public int? MaxTicketPerOrder { get; set; }
  public string LimitType { get; set; } = string.Empty;
  public string LimitValue { get; set; } = string.Empty;
  public string LimitBadgeText { get; set; } = string.Empty;
  public int? TotalOrders { get; set; }
  public decimal? TotalSpent { get; set; }
    public int PaidOrders { get; set; }
    public int RefundedOrders { get; set; }
    public DateTime? LastOrderTime { get; set; }
  public DateTime? CreateAt { get; set; }
 }

 public class ManageUserFormViewModel
 {
  public bool IsDeleted { get; set; }
  public int UserId { get; set; }
  public string Fullname { get; set; } = string.Empty;
  public int? TotalOrders { get; set; }
  public decimal? TotalSpent { get; set; }
    public int PaidOrders { get; set; }
    public int RefundedOrders { get; set; }
    public DateTime? LastOrderTime { get; set; }
  public string Email { get; set; } = string.Empty;
  public string Phone { get; set; } = string.Empty;
  public string DoB { get; set; } = string.Empty;
  public byte? Gender { get; set; } = 1;
  public string GenderName { get; set; } = string.Empty;
  public int UserStatus { get; set; } = 1;
  public string StatusCode { get; set; } = string.Empty;
  public string StatusName { get; set; } = string.Empty;
  public int? MaxTicketPerOrder { get; set; }
  public string LimitType { get; set; } = string.Empty;
  public string LimitValue { get; set; } = string.Empty;
  public string LimitBadgeText { get; set; } = string.Empty;
  public DateTime? CreateAt { get; set; }
  public List<ManageUserOrderHistoryItemViewModel> RecentOrders { get; set; } = new();
 }

 public class ManageUserOrderHistoryListViewModel
 {
  public int UserId { get; set; }
  public string? Status { get; set; }
  public int PageIndex { get; set; } = 1;
  public int PageSize { get; set; } = 10;
  public int TotalRecords { get; set; }
  public List<ManageUserOrderHistoryItemViewModel> Orders { get; set; } = new List<ManageUserOrderHistoryItemViewModel>();
 }

 public class ManageUserOrderHistoryItemViewModel
 {
  public long OrderId { get; set; }
  public string OrderCode { get; set; } = string.Empty;
  public DateTime? OrderTime { get; set; }
  public decimal? TotalAmount { get; set; }
  public string Status { get; set; } = string.Empty;
  public DateTime? ShowTime { get; set; }
  public DateTime? ScheduleTime { get; set; }
  public string ShowName { get; set; } = string.Empty;
  public int? TicketCount { get; set; }
 }

 public class ManageUserCreatePostModel
 {
  [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
  [MaxLength(50, ErrorMessage = "Họ và tên tối đa 50 ký tự.")]
  public string Fullname { get; set; } = string.Empty;

  [Required(ErrorMessage = "Vui lòng nhập email.")]
  [CustomerEmail]
  [MaxLength(100, ErrorMessage = "Email tối đa 100 ký tự.")]
  public string Email { get; set; } = string.Empty;

  [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
  [CustomerPhone]
  public string Phone { get; set; } = string.Empty;

  public string? DoB { get; set; }

  [Range(0, 2, ErrorMessage = "Giới tính không hợp lệ.")]
  public byte? Gender { get; set; }

  public int? MaxTicketPerOrder { get; set; }

  [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
  [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
  public string Password { get; set; } = string.Empty;

  [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu.")]
  [Compare(nameof(Password), ErrorMessage = "Mật khẩu nhập lại không khớp.")]
  public string ConfirmPassword { get; set; } = string.Empty;
 }

 public class ManageUserUpdatePostModel
 {
  [Range(1, int.MaxValue, ErrorMessage = "UserId không hợp lệ.")]
  public int UserId { get; set; }

  [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
  [MaxLength(50, ErrorMessage = "Họ và tên tối đa 50 ký tự.")]
  public string Fullname { get; set; } = string.Empty;

  [Required(ErrorMessage = "Vui lòng nhập email.")]
  [CustomerEmail]
  [MaxLength(100, ErrorMessage = "Email tối đa 100 ký tự.")]
  public string Email { get; set; } = string.Empty;

  [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
  [CustomerPhone]
  public string Phone { get; set; } = string.Empty;

  public string? DoB { get; set; }

  [Range(0, 2, ErrorMessage = "Giới tính không hợp lệ.")]
  public byte? Gender { get; set; }

  public int? MaxTicketPerOrder { get; set; }

  [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
  public string? Password { get; set; }
 }

 public class ManageUserStatusPostModel
 {
  [Range(1, int.MaxValue, ErrorMessage = "UserId không hợp lệ.")]
  public int UserId { get; set; }

  public int UserStatus { get; set; }
 }

 public class ManageUserDeletePostModel
 {
  [Range(1, int.MaxValue, ErrorMessage = "UserId không hợp lệ.")]
  public int UserId { get; set; }
  [MaxLength(255)]
  public string Reason { get; set; } = string.Empty;
 }

 public class ManageUserResetPasswordPostModel
 {
  [Range(1, int.MaxValue, ErrorMessage = "UserId không hợp lệ.")]
  public int UserId { get; set; }

  [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới.")]
  [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
  public string NewPassword { get; set; } = string.Empty;

  [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu.")]
  [Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu nhập lại không khớp.")]
  public string ConfirmPassword { get; set; } = string.Empty;
 }

 public class ManageUserBatchLimitPostModel
 {
  public List<int> UserIds { get; set; } = new List<int>();
  public int? MaxTicketPerOrder { get; set; }
 }
}
