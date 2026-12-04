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
        public partial class CircusAPIsCDN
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

            public class DeleteMultiObjectByFullPathRequestData : RequestData
            {
                /// <summary>
                ///  Full path của object muốn xóa
                /// </summary>
                public List<string> ListPath { get; set; } = null!;
            }
        }
    }
}
