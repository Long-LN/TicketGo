using Lib.Utils.Attributes.Validate;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http;

namespace Model.CDN
{
    public class UploadObjectRequestData : RequestData
    {
        /// <summary>
        /// File tối đa 20 MB; binding cho phép đuôi JPG/JPEG/PNG/WebP/SVG/PDF.
        /// UploadObjectAsync nhận file không rỗng: JPG/JPEG/PNG và WebP tĩnh trong thư mục media được phép.
        /// SVG cần AllowSvg, MIME image/svg+xml, thư mục CMS-Editor/Staff/SitePartner/Capability và nội dung tĩnh an toàn.
        /// PDF qua được binding nhưng bị dịch vụ upload này từ chối.
        /// </summary>
        [AllowedExtensions(".jpg", ".png", ".jpeg", ".webp", ".svg", ".pdf")]
        [MaxFileSize(20971520)]
        public IFormFile File { get; set; } = null!;
        public string? FilePath { get; set; } = null!;
        public string? FileName { get; set; }
        public bool AllowSvg { get; set; }
    }

    public class UploadImageRequestData : RequestData
    {
        [AllowedExtensions(".jpg", ".png", ".jpeg")]
        [MaxFileSize(104857600)]
        public IFormFile File { get; set; } = null!;
        public string? FilePath { get; set; } = null!;
        public string? FileName { get; set; }
    }

    public class UploadMultiImageRequestData : RequestData
    {
        /// <summary>
        /// 
        /// </summary>
        [AllowedExtensions(".jpg", ".png", ".jpeg")]
        [MaxFileSize(104857600)]
        public List<IFormFile> Files { get; set; } = null!;
        public string? FilePath { get; set; } = null!;
    }

    public class UploadPdfRequestData : RequestData
    {
        [AllowedExtensions(".pdf")]
        [MaxFileSize(104857600)]
        public IFormFile File { get; set; } = null!;
        public string? FilePath { get; set; } = null!;
        public string? FileName { get; set; }
    }

    public class DeleteObjectByFullPathRequestData : RequestData
    {
        /// <summary>
        ///  Full path của object muốn xóa
        /// </summary>
        public string FullPath { get; set; } = null!;
    }
}
