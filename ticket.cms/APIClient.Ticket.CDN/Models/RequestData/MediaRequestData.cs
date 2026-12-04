using Lib.Utils.Attributes.Validate;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.Ticket.CDN.Models
{
    public partial class ClientRequest
    {
        public partial class TicketAPIsCDN
        {
            public class UploadObjectRequestData : RequestData
            {
                [AllowedExtensions(".jpg", ".png", ".mp4", ".jpeg", ".pdf")]
                [MaxFileSize(104857600)]
                public IFormFile File { get; set; } = null!;
                public string? FilePath { get; set; } = null!;
                public string? FileName { get; set; }
            }

            public class UploadImageRequestData : RequestData
            {
                /// <summary>
                /// File JPG/JPEG/PNG, WebP tĩnh hoặc SVG; binding client giới hạn 100 MB, APIs.CDN giới hạn 20 MB.
                /// SVG cần AllowSvg, MIME image/svg+xml, thư mục CMS-Editor/Staff/SitePartner/Capability và nội dung tĩnh an toàn.
                /// WebP tĩnh dùng chung chính sách ảnh raster của CDN.
                /// </summary>
                [AllowedExtensions(".jpg", ".png", ".jpeg", ".webp", ".svg")]
                [MaxFileSize(104857600)]
                public IFormFile File { get; set; } = null!;
                public string? FilePath { get; set; } = null!;
                public string? FileName { get; set; }
                public bool AllowSvg { get; set; }
            }

            public class UploadMultiImageRequestData : RequestData
            {
                /// <summary>
                /// 
                /// </summary>
                [AllowedExtensions(".jpg", ".png", ".jpeg", ".webp")]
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

            public class DeleteMultiObjectByFullPathRequestData : RequestData
            {
                /// <summary>
                ///  Full path của object muốn xóa
                /// </summary>
                public List<string> ListPath { get; set; } = null!;
            }

            public class GetListObjectRequestData : RequestData
            {
                public string Prefix { get; set; } = "Ticket/CMS-Editor/";
                public int MaxKeys { get; set; } = 1000;
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
                public bool Recursive { get; set; } = false;
            }
        }
    }
}
