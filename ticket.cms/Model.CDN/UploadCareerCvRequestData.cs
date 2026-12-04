using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Model.CDN
{
    public sealed class UploadCareerCvRequestData
    {
        [Required]
        public IFormFile File { get; set; } = null!;
    }
}
