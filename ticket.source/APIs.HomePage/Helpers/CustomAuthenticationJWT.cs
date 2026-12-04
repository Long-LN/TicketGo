using Lib.Utils;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Services.Common.IService;
using Services.Common.Models;
using System.Security.Claims;
using System.Security.Principal;
using System.Text;

namespace APIs.HomePage.Helpers
{
    public static class CustomAuthenticationJWT
    {
        public static IServiceCollection AddAuthenticationCustom(
            this IHostApplicationBuilder builder)
        {
            var jwtSettings = builder.Configuration.GetSection("Jwt");
            var key = Encoding.ASCII.GetBytes(jwtSettings["Key"]!);
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings["Issuer"],
                    ValidateAudience = true,
                    ValidAudience = jwtSettings["Audience"],
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ClockSkew = TimeSpan.Zero
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
                        {
                            context.Response.Headers.CacheControl = "no-store";
                            if (!builder.Environment.IsDevelopment()
                                || !int.TryParse(context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var localUserId)
                                || localUserId <= 0)
                            {
                                context.Fail("Invalid local identity.");
                                return;
                            }
                            var localSessionId = context.Principal?.FindFirst(Service.HomePage.Service.LocalCustomerAuthService.SessionClaim)?.Value ?? "";
                            var localService = context.HttpContext.RequestServices.GetRequiredService<Service.HomePage.IService.ILocalCustomerAuthService>();
                            var localResult = await localService.ValidateAsync(localUserId, localSessionId, context.HttpContext.RequestAborted);
                            if (!localResult.Status)
                            {
                                if (localResult.ResponseCode == Lib.Utils.Enum.EResponseCode.EXCEPTION.Id)
                                {
                                    context.HttpContext.Items["LocalCustomerSessionUnavailable"] = true;
                                }
                                context.Fail("Local session is unavailable or revoked.");
                            }
                            else
                            {
                                context.HttpContext.Items[typeof(Model.HomePage.LocalCustomerProfile)] = localResult.Data;
                            }
                            return;
                        }
                        // 1. Lấy IAccessTokenService từ DI Container
                        var accessTokenService = context.HttpContext.RequestServices.GetRequiredService<IAccessTokenService>();

                        // 2. Lấy các Claim từ Principal (đã được middleware giải mã)
                        var claims = context.Principal?.Claims;

                        if (claims == null)
                        {
                            context.Fail("Unauthorized: No claims found.");
                            return;
                        }

                        // 3. Map Claims ngược lại object RequestData của bạn
                        var requestData = new CheckAccessToken_RequestData
                        {
                            UserID = int.Parse(context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0"),
                            AccessToken = context.Principal?.FindFirst("AccessToken")?.Value ?? "",
                            DeviceDetail = context.Principal?.FindFirst("DeviceDetail")?.Value ?? ""
                        };

                        // 4. Gọi Service để kiểm tra
                        NLogLogger.LogInfo($"OnTokenValidated -> requestData: {requestData.ObjectToString()}");
                        var rsCheck = await accessTokenService.CheckAccessToken(requestData);
                        NLogLogger.LogInfo($"OnTokenValidated -> reponseData: {rsCheck.ObjectToString()}");

                        if (!rsCheck.Status)
                        {
                            context.Fail("Token is invalid or has been revoked.");
                        }
                    },
                    OnForbidden = async context =>
                    {
                        if (!builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
                        {
                            NLogLogger.LogInfo($"OnForbidden -> {context.Result}");
                        }
                    },
                    OnAuthenticationFailed = async context =>
                    {
                        if (!builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
                        {
                            NLogLogger.LogInfo($"OnAuthenticationFailed -> {context.Result}");
                        }
                    },
                    OnChallenge = async context =>
                    {
                        // Ngăn chặn phản hồi mặc định
                        context.HandleResponse();

                        if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
                        {
                            context.Response.Headers.CacheControl = "no-store";
                            var unavailable = context.HttpContext.Items.ContainsKey("LocalCustomerSessionUnavailable");
                            context.Response.StatusCode = unavailable ? 503 : 401;
                            await context.Response.WriteAsJsonAsync(new DataResponsive().returnData(unavailable
                                ? Lib.Utils.Enum.EResponseCode.EXCEPTION : Lib.Utils.Enum.EResponseCode.ACCESSTOKEN_INVALID));
                            return;
                        }

                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.ContentType = "application/json";

                        var response = new ErrorForbiden
                        {
                            ResponseCode = -401,
                            Description = "Unauthorize!!"
                        };
                        NLogLogger.LogInfo($"OnChallenge -> {response}");
                        await context.Response.WriteAsJsonAsync(response);
                    }
                };
            });

            return builder.Services;
        }
    }

    public static class UserInfoExtentions
    {
        public static long GetID(this ClaimsPrincipal User)
        {
            long.TryParse(User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0", out var userId);
            return userId;
        }
        public static string GetAccessToken(this ClaimsPrincipal User)
        {
            return User?.FindFirst("AccessToken")?.Value ?? "";
        }
        public static string GetDeviceDetail(this ClaimsPrincipal User)
        {
            return User?.FindFirst("DeviceDetail")?.Value ?? "";
        }
    }
}
