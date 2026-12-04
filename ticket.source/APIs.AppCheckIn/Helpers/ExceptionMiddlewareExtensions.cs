using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace APIs.AppCheckIn.Helpers
{
    /// <summary>
    /// Middelware xử lý ghi lỗi 500 Internal vào log. 
    /// </summary>
    public static class ExceptionMiddlewareExtensions
    {
        public static void UseConfigureExceptionHandler(this IApplicationBuilder app)
        {
            app.UseExceptionHandler(appError =>
            {
                appError.Run(async context =>
                {
                    // Có thể tùy chỉnh StatusCode ở đây, mặc định là 500(InternalServerError).
                    //context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    context.Response.ContentType = "application/json";
                    var contextFeature = context.Features.Get<IExceptionHandlerFeature>();
                    if (contextFeature != null)
                    {
                        NLogLogger.PublishException(contextFeature.Error);
                        await context.Response.WriteAsync(new ErrorException()
                        {
                            ResponseCode = -500,
                            Description = "Có lỗi xảy ra ở phía máy chủ, vui lòng thử lại sau"
                        }.ToString());
                    }
                });
            });
        }
    }
}
