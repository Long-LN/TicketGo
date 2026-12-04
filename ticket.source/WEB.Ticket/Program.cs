using APIClient.TicketAPIs.HomePage;
using APIClient.LibraryAPIs;
using DBHelpers;
using Identity;
using Identity.WebTicket;
using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Hosting;
using System.Globalization;
using System.Net.Mime;
using WEB.Ticket.Helpers;

var builder = WebApplication.CreateBuilder(args);
Config.configuration = builder.Configuration;
builder.AddServiceDefaults();
builder.Configuration.AddJsonFile(ConfigMapFileProvider.FromRelativePath("config"),
           builder.Environment.IsDevelopment() ? "appsettings.Development.json" : "appsettings.json",
           optional: true,
           reloadOnChange: true);
if ((builder.Configuration.GetValue<bool?>("Ticket:Aspire:Enabled") ?? builder.Configuration.GetValue<bool>("Ticket:Aspire:Enabled")))
{
    builder.Configuration.AddEnvironmentVariables();
}
builder.AddLocalDevelopment();
builder.Services.AddControllersWithViews(options =>
{
    if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
    {
        options.Filters.Add(new LocalCustomerLegacyActionsFilter());
    }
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
        Name = "cookieLogin",
        Path = "/",
        SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax,
        SecurePolicy = CookieSecurePolicy.SameAsRequest
    };
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    var url = $"{builder.Configuration.GetSection("PathBase").Value}/dang-nhap".TrimStart('/');
    options.LoginPath = new PathString($"/{url}");
    options.ReturnUrlParameter = "returnUrl";
    options.SlidingExpiration = true;
    if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
    {
        options.Cookie.HttpOnly = true;
        options.SlidingExpiration = false;
        options.EventsType = typeof(LocalCustomerCookieEvents);
    }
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

builder.AddTicketAPIsHomePageClients();
if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled") && builder.Environment.IsDevelopment())
{
    if (builder.Configuration.GetValue<bool>("Ticket:Local:VnpayOfflineEnabled"))
    {
        builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
    }
    builder.Services.AddScoped<LocalCustomerCookieEvents>();
    var localCustomerClient = builder.Services.AddHttpClient<APIClient.TicketAPIs.HomePage.IAPIClient.ILocalCustomerClient, APIClient.TicketAPIs.HomePage.APIClient.LocalCustomerClient>(client =>
    {
        client.BaseAddress = new Uri((builder.Configuration["APIClient:TicketHomePage"] ?? throw new InvalidOperationException("Missing local API address.")).TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(10);
    });
#pragma warning disable EXTEXP0001
    Microsoft.Extensions.DependencyInjection.ResilienceHttpClientBuilderExtensions.RemoveAllResilienceHandlers(localCustomerClient);
#pragma warning restore EXTEXP0001
    if (builder.Configuration.GetValue<bool>("Ticket:Local:SeatHoldsEnabled"))
    {
        builder.Services.AddSignalR();
        var localBookingClient = builder.Services.AddHttpClient<APIClient.TicketAPIs.HomePage.IAPIClient.ILocalBookingClient, APIClient.TicketAPIs.HomePage.APIClient.LocalBookingClient>(client =>
        {
            client.BaseAddress = new Uri((builder.Configuration["APIClient:TicketHomePage"] ?? throw new InvalidOperationException("Missing local API address.")).TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(15);
        });
#pragma warning disable EXTEXP0001
        Microsoft.Extensions.DependencyInjection.ResilienceHttpClientBuilderExtensions.RemoveAllResilienceHandlers(localBookingClient);
#pragma warning restore EXTEXP0001
    }
}
builder.AddLibraryAPIsClients();

var app = builder.Build();
app.UseLocalDevelopment();
if (!builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
{
    app.Use(async (context, next) =>
    {
        context.Request.Headers["X-Forwarded-Proto"] = "https"; // ép buộc sử dụng https
        await next();
    });
}
app.UseForwardedHeaders();
app.UsePathBase(builder.Configuration.GetSection("PathBase").Value);
app.UseStaticFiles();
app.UseConfigureExceptionHandlerWithViews(); // Internal 500 thì ghi lỗi vào Log chuyển màn 500
app.UseCookiePolicy();
app.UseRouting();
if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled") && builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Ticket:Local:SeatHoldsEnabled"))
{
    app.Use(async (context, next) =>
    {
        if (context.Request.Path.StartsWithSegments("/local-seat-hub"))
        {
            context.Response.Headers.CacheControl = "no-store";
            var expectedOrigin = context.Request.Scheme + "://" + context.Request.Host;
            if (context.Request.Headers.Origin.Count != 1 || !string.Equals(context.Request.Headers.Origin[0], expectedOrigin, StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = 403;
                return;
            }
        }
        await next();
    });
    app.MapHub<WEB.Ticket.Hubs.LocalSeatHub>("/local-seat-hub", options => options.CloseOnAuthenticationExpiration = true);
}
if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
{
    app.UseSession();
    app.UseAuthentication();
    app.UseAuthorization();
}
else
{
    app.UseAuthorization();
    app.UseSession();
}
app.UseConfigureAppContext(); // Config IHttpContextAccessor vào AppContext 
InjectHelper.Initialize(app.Services);
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapDefaultEndpoints();
var cultureInfo = new CultureInfo("vi-VN");
CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;
app.Run();
