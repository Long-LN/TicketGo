using System.ComponentModel.DataAnnotations;

namespace Model.HomePage
{
    public class HomePageSubmitConsultationRequestData
    {
        [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
        [StringLength(100, ErrorMessage = "Họ và tên không được vượt quá 100 ký tự.")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [RegularExpression(@"[+0-9 ()-]{9,20}", ErrorMessage = "Số điện thoại không đúng định dạng.")]
        [Phone(ErrorMessage = "Số điện thoại không đúng định dạng.")]
        public string PhoneNumber { get; set; } = "";

        [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
        [StringLength(100, ErrorMessage = "Email không được vượt quá 100 ký tự.")]
        public string? Email { get; set; }

        [StringLength(200, ErrorMessage = "Dự án quan tâm không được vượt quá 200 ký tự.")]
        public string? InterestedProject { get; set; }

        [StringLength(45, ErrorMessage = "Địa chỉ IP không hợp lệ.")]
        public string? IpAddress { get; set; }
    }

    public class HomePageConsultationModel
    {
        public long SubmissionId { get; set; }
    }
}
