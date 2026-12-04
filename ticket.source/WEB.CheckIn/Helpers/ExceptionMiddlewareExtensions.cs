using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using System.IO;
using System.Net;
using System.Security.Policy;

namespace WEB.CheckIn.Helpers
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
                        NLogLogger.LogInfo($"Internal Server Error. \n {contextFeature.Error}");
                        await context.Response.WriteAsync(new ErrorException()
                        {
                            ResponseCode = context.Response.StatusCode,
                            Description = "Internal Server Error."
                        }.ToString());
                    }
                });
            });
        }

        public static void UseConfigureExceptionHandlerWithViews(this IApplicationBuilder app)
        {
            // Cấu hình để chuyển hướng đến các route cụ thể cho từng mã trạng thái
            app.UseStatusCodePages(context =>
            {
                var response = context.HttpContext.Response;

                if (response.StatusCode == 404)
                {
                    if (context.HttpContext.Request.Path.Value.Contains("."))
                    {
                        return Task.CompletedTask;
                    }
                    NLogLogger.LogInfo($"404 NotFound. {context.HttpContext.Request.Path}");
                    response.Redirect($"{IdentityHelper.RootUrl}not-found");
                }
                if (response.StatusCode == 403)
                {
                    if (context.HttpContext.Request.Path.Value.Contains("."))
                    {
                        return Task.CompletedTask;
                    }
                    NLogLogger.LogInfo($"403 Forbidden. {context.HttpContext.Request.Path}");
                    response.Redirect($"{IdentityHelper.RootUrl}forbidden");
                }
                return Task.CompletedTask;
            });

            app.UseExceptionHandler(appError =>
            {
                appError.Run(context =>
                {
                    // Có thể tùy chỉnh StatusCode ở đây, mặc định là 500(InternalServerError).
                    //context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    context.Response.ContentType = "application/json";
                    var contextFeature = context.Features.Get<IExceptionHandlerFeature>();
                    if (contextFeature != null)
                    {
                        NLogLogger.LogInfo($"Internal Server Error. \n {contextFeature.Error}");
                        context.Response.Redirect($"{IdentityHelper.RootUrl}error");
                    }

                    return Task.CompletedTask;
                });
            });
        }
    }
}
