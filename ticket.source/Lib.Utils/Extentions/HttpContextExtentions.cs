using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace Lib.Utils.Extentions
{
    public static class HttpContextExtentions
    {
        public static string ClientIP(this HttpContext httpContext)
        {
            try
            {
                var clientIP = httpContext.Request.Headers["X-Forwarded-For"].ToString();
                if (string.IsNullOrEmpty(clientIP)) clientIP = httpContext.Connection.RemoteIpAddress.ToString();
                if (!string.IsNullOrEmpty(clientIP) && clientIP.Split(',').Length > 1) clientIP = clientIP.Split(',')[0];
                return clientIP;
            }
            catch
            {
                return httpContext.Connection.RemoteIpAddress.ToString();
            }
        }
    }
}
