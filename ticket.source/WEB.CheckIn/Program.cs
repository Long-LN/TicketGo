using DBHelpers;
using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Hosting;
using System.Net.Mime;
using WEB.CheckIn.Helpers;
using WEB.CheckIn.Services;

var builder = WebApplication.CreateBuilder(args);
Config.configuration = builder.Configuration;
builder.AddServiceDefaults();
builder.Configuration.AddJsonFile(ConfigMapFileProvider.FromRelativePath("config"),
           builder.Environment.IsDevelopment() ? "appsettings.Development.json" : "appsettings.json",
           optional: true,
           reloadOnChange: true);
builder.AddLocalDevelopment();
builder.Services.AddControllersWithViews(options =>
{
    // Ưu tiên binder này để parse DateTime theo định dạng dd-MM-yyyy
    options.ModelBinderProviders.Insert(0, new DateTimeBinderProvider());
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
    options.AccessDeniedPath = new PathString("/Home/ErrorPermission");
    options.Cookie = new CookieBuilder
    {
        Name = "cookieCheckIn",
        Path = "/",
        SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax,
        SecurePolicy = CookieSecurePolicy.SameAsRequest
    };
    options.ExpireTimeSpan = TimeSpan.FromHours(24);
    options.LoginPath = new PathString($"/{builder.Configuration.GetSection("PathBase").Value}/Account/Login");
    options.ReturnUrlParameter = "returnUrl";
    options.SlidingExpiration = true;
});
builder.Services.AddHttpClient<IGateWebServiceClient, GateWebServiceClientImpl>();
if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled") && builder.Environment.IsDevelopment())
{
    builder.Services.AddDataProtection();
    var gateClient = builder.Services.AddHttpClient<LocalGateClient>(client =>
    {
        client.BaseAddress = new Uri("http://localhost:5616/");
        client.Timeout = TimeSpan.FromSeconds(15);
    });
#pragma warning disable EXTEXP0001
    Microsoft.Extensions.DependencyInjection.ResilienceHttpClientBuilderExtensions.RemoveAllResilienceHandlers(gateClient);
#pragma warning restore EXTEXP0001
}

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(24);//You can set Time   
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Name = "CheckInSession"; // <--- Add line
    options.Cookie.IsEssential = true;
});

builder.Services.AddAuthorization();
builder.Services.AddSingleton<IdentityHelper>();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor |
        Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});
var app = builder.Build();
app.UseLocalDevelopment();
if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
{
    app.Use(async (context, next) =>
    {
        if (context.Request.Path == "/" && builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Ticket:Local:GateEnabled"))
        {
            context.Response.Redirect("/local-gate");
            return;
        }
        if (context.Request.Path == "/health" || context.Request.Path == "/alive" || context.Request.Path == "/ticket-favicon.png" || context.Request.Path.StartsWithSegments("/local-gate") || context.Request.Path.StartsWithSegments("/lib/jsqr") || context.Request.Path.StartsWithSegments("/js/local-gate.js")) await next();
        else context.Response.StatusCode = 503;
    });
}
app.Use(async (context, next) =>
{
    if (!builder.Configuration.GetValue<bool>("Ticket:Local:Enabled")) context.Request.Headers["X-Forwarded-Proto"] = "https"; // legacy deployment behavior
    await next();
});
if (!builder.Configuration.GetValue<bool>("Ticket:Local:Enabled")) app.UseForwardedHeaders();
app.UsePathBase(builder.Configuration.GetSection("PathBase").Value);
app.UseStaticFiles();
app.UseConfigureExceptionHandlerWithViews(); // Internal 500 thì ghi lỗi vào Log chuyển màn 500
app.UseCookiePolicy();
app.UseRouting();
app.UseAuthorization();
app.UseSession();
app.UseConfigureAppContext(); // Config IHttpContextAccessor vào AppContext 
InjectHelper.Initialize(app.Services);
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapDefaultEndpoints();
app.Run();
