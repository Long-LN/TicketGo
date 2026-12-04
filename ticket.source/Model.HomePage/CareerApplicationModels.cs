using System.ComponentModel.DataAnnotations;
using Lib.Utils.Attributes.Validate;
using Microsoft.AspNetCore.Http;

namespace Model.HomePage;

public sealed class CareerApplicationRequestData
{
    [Range(1, int.MaxValue)]
    public int ArticleID { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = "";

    [Required, StringLength(20), RegularExpression(@"[0-9+ .()-]{9,20}")]
    public string PhoneNumber { get; set; } = "";

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = "";

    [Required, AllowedExtensions(".pdf", ".doc", ".docx"), MaxFileSize(10485760)]
    public IFormFile CvFile { get; set; } = null!;
}

public sealed class CareerApplicationResponseData
{
    public long SubmissionId { get; set; }
    public string AppliedPosition { get; set; } = "";
}
