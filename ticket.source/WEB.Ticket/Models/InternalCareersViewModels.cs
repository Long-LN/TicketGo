using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils.Models;
using System.ComponentModel.DataAnnotations;

namespace WEB.Ticket.Models
{
    public sealed class InternalActivityIndexViewModel
    {
        public List<HomeNewsViewModel> Articles { get; set; } = [];
        public bool ArticlesAvailable { get; set; }
    }

    public sealed class InternalActivityDetailViewModel
    {
        public ClientResponse.CircusAPIs.HomePageNewsDetailModel? Article { get; set; }
        public string? ImageUrl { get; set; }
        public string? SeoImageUrl { get; set; }
        public bool IsNotFound { get; set; }
    }

    public sealed class RecruitmentIndexViewModel
    {
        public PagingResponse<HomeNewsViewModel> Articles { get; set; } = new();
        public bool ArticlesAvailable { get; set; }
    }

    public sealed class RecruitmentDetailViewModel
    {
        public ClientResponse.CircusAPIs.HomePageNewsDetailModel? Article { get; set; }
        public string? ImageUrl { get; set; }
        public string? SeoImageUrl { get; set; }
        public bool IsNotFound { get; set; }
    }

    public sealed class CareerApplicationFormViewModel
    {
        public IReadOnlyList<CareerPositionViewModel> Positions { get; set; } = [];
        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn vị trí ứng tuyển.")]
        public int ArticleID { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
        [StringLength(100)]
        public string FullName { get; set; } = "";
        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [StringLength(20)]
        [RegularExpression(@"[0-9+ .()-]{9,20}", ErrorMessage = "Số điện thoại không hợp lệ.")]
        public string PhoneNumber { get; set; } = "";
        [Required(ErrorMessage = "Vui lòng nhập email.")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
        [StringLength(100)]
        public string Email { get; set; } = "";
        [Required(ErrorMessage = "Vui lòng đính kèm CV.")]
        public IFormFile? CvFile { get; set; }
    }

    public sealed class CareerPositionViewModel
    {
        public int ArticleID { get; set; }
        public string Title { get; set; } = "";
    }

    public sealed class CareerApplicationReceiptViewModel
    {
        public long SubmissionId { get; set; }
        public string AppliedPosition { get; set; } = "";
        public string FullName { get; set; } = "";
        public string PhoneNumber { get; set; } = "";
        public string Email { get; set; } = "";
        public string CvFileName { get; set; } = "";
    }
}
