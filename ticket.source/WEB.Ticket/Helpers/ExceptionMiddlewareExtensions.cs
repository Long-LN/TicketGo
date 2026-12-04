using Identity.WebTicket;
using Lib.Utils;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.IO;
using System.Net;
using System.Security.Policy;

namespace WEB.Ticket.Helpers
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
                            ResponseCode = -500,
                            Description = "Internal Server Error."
                        }.ToString());
                    }
                });
            });
        }

        public static void UseConfigureExceptionHandlerWithViews(this IApplicationBuilder app)
        {
            var isLocal = app.ApplicationServices.GetRequiredService<IConfiguration>().GetValue<bool>("Ticket:Local:Enabled");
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
                    if (isLocal)
                    {
                        response.ContentType = "text/plain; charset=utf-8";
                        return response.WriteAsync("Không tìm thấy trang.");
                    }
                    NLogLogger.LogInfo($"404 NotFound. {context.HttpContext.Request.Path}");
                    response.Redirect($"https://localhost/");
                }
                if (response.StatusCode != (int)HttpStatusCode.OK)
                {
                    NLogLogger.LogInfo($"response({response.StatusCode})");
                }
                return Task.CompletedTask;
            });

            app.UseExceptionHandler(appError =>
            {
                appError.Run(context =>
                {
                    if (isLocal)
                    {
                        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                        context.Response.ContentType = "text/plain; charset=utf-8";
                        return context.Response.WriteAsync("Có lỗi khi xử lý yêu cầu. Vui lòng thử lại.");
                    }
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
