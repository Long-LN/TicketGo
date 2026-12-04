using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Net.Http;
using System.Text;
using Lib.Utils.Enum;

namespace Lib.Utils.Models
{
    public class ResponseData
    {
        /// <summary>
        /// Mã lỗi của request, được mô tả theo từng method
        /// </summary>
        [Required]
        public int ResponseCode { get; set; }
        /// <summary>
        /// Mô tả thông báo 
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Dữ liệu mở rộng cho một số resonspe
        /// </summary>
        public string Extend { get; set; }
    }

    public class HttpResult
    {
        public HttpResponseMessage Response { get; set; }
        public string Content { get; set; }
    }
}
