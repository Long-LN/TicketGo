using System.ComponentModel.DataAnnotations;

namespace Model.HomePage;

public class HomePageSubmitTrainingRequestData
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
    [StringLength(100, ErrorMessage = "Họ và tên tối đa 100 ký tự.")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [StringLength(20)]
    [RegularExpression(@"[+0-9 ()-]{9,20}", ErrorMessage = "Số điện thoại không đúng định dạng.")]
    [Phone(ErrorMessage = "Số điện thoại không đúng định dạng.")]
    public string PhoneNumber { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [StringLength(100, ErrorMessage = "Email tối đa 100 ký tự.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    public string Email { get; set; } = "";

    [StringLength(255, ErrorMessage = "Khóa học quan tâm tối đa 255 ký tự.")]
    public string? InterestedCourse { get; set; }
    public string? Message { get; set; }
    [StringLength(45)]
    public string? IpAddress { get; set; }
}
