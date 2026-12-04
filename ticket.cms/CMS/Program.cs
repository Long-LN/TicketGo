using APIClient.Ticket.Admin;
using APIClient.Ticket.CDN;
using APIClient.LibraryAPIs;
using AspireApp.ServiceDefaults;
using CMS.Helpers;
using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DAOImpl;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DAOImpl;
using MySQLHelpers;
using Lib.Utils;
using Lib.Utils.Attributes;
using Lib.Utils.Helper;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Mvc.DataAnnotations;
using System.Net;
using System.Globalization;
using System.Net.Mime;

var builder = WebApplication.CreateBuilder(args);
Config.configuration = builder.Configuration;

builder.Configuration.AddJsonFile(CMS.Helpers.ConfigMapFileProvider.FromRelativePath("config"),
           builder.Environment.IsDevelopment() ? "appsettings.Development.json" : "appsettings.json",
           optional: true,
           reloadOnChange: true);
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets<Program>(optional: true);
}
builder.AddServiceDefaults();
builder.Configuration.AddEnvironmentVariables();
builder.AddLocalDevelopment();
builder.Services.AddControllersWithViews(options =>
{
    // Ưu tiên binder này để parse DateTime theo định dạng dd-MM-yyyy
    options.ModelBinderProviders.Insert(0, new DateTimeBinderProvider());
    options.ModelMetadataDetailsProviders.Add(new Lib.Utils.Attributes.ViValidationMetadataProvider());
}).AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = null)
    .ConfigureApiBehaviorOptions(options =>
    {
        options.SuppressModelStateInvalidFilter = true;
        options.InvalidModelStateResponseFactory = actionContext =>
        {
            // Đổi model response khi validationFailed
            var result = new ValidationFailedResult(actionContext.ModelState);

            // TODO: add `using System.Net.Mime;` to resolve MediaTypeNames
            result.ContentTypes.Add(MediaTypeNames.Application.Json);
            result.ContentTypes.Add(MediaTypeNames.Application.Xml);
            result.ContentTypes.Add(MediaTypeNames.Multipart.FormData);

            return result;
        };
    });
builder.Services.Configure<JsonOptions>(options =>
{
    options.SerializerOptions.Converters.Add(new DateTimeJsonConverter());
});

// Lấy danh sách URL từ cấu hình
var urlConfigs = builder.Configuration.GetSection("URLs").Get<Dictionary<string, string>>() ?? new Dictionary<string, string>();
foreach (var urlEntry in urlConfigs)
{
    builder.Services.AddHttpClient(urlEntry.Key, c =>
    {
        c.BaseAddress = new Uri(urlEntry.Value);
        c.DefaultRequestHeaders.Add("Accept", "application/json");
    });
}
builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthentication("LoginAuthen").AddCookie("LoginAuthen", options =>
{
    options.AccessDeniedPath = new PathString($"{builder.Configuration.GetSection("PathBase").Value}/forbidden");
    options.Cookie = new CookieBuilder
    {
        Name = "cookieCMS",
        Path = "/",
        SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax,
        SecurePolicy = CookieSecurePolicy.SameAsRequest
    };
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.LoginPath = new PathString($"{builder.Configuration.GetSection("PathBase").Value}/Account/FormLogin");
    options.ReturnUrlParameter = "returnUrl";
    options.SlidingExpiration = true;
});

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);//You can set Time   
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Name = "LoginAuthen"; // <--- Add line
    options.Cookie.IsEssential = true;
});

builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});
builder.Services.AddSingleton<IdentityHelper>();
builder.Services.AddSingleton<IValidationAttributeAdapterProvider, ViValidationAttributeAdapterProvider>();
builder.Services.Configure<ImageUrlOptions>(builder.Configuration.GetSection("ImageUrlOptions"));
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
});
builder.Services.AddMySQLHelperFactory()
    .AddDAO<IUsersLogDAO, UsersLogDAOImpl>()
    .AddDAO<IUsersDAO, UsersDAOImpl>()
    .AddDAO<IUserRoleDAO, UserRoleDAOImpl>()
    .AddDAO<IFunctionsDAO, FunctionsDAOImpl>()
    .AddDAO<IErrorLogDAO, ErrorLogDAOImpl>()
    .AddDAO<IGroupUserDAO, GroupUserDAOImpl>()
    .BuildRegistry();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor |
        Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
    options.KnownProxies.Clear();
});

// Đăng ký các API client
builder.AddTicketAPIsAdminClients();
builder.AddTicketAPIsCDNClients();
builder.AddLibraryAPIsClients();

var app = builder.Build();
app.UseLocalDevelopment();
app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        // Deployed CMS is exposed over HTTPS; local development keeps the request scheme.
        context.Request.Scheme = Uri.UriSchemeHttps;
        await next();
    });
}
app.UsePathBase(builder.Configuration.GetSection("PathBase").Value);
app.UseStaticFiles();
app.UseConfigureExceptionHandlerWithViews(); // Internal 500 thì ghi lỗi vào Log chuyển màn 500
app.UseCookiePolicy();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();
app.UseConfigureAppContext(); // Config IHttpContextAccessor vào AppContext 
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapDefaultEndpoints();
var cultureInfo = new CultureInfo("vi-VN");
CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;
app.Run();
