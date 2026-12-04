using APIClient.LibraryAPIs;
using APIs.HomePage.Helpers;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using FluentAssertions.Common;
using Lib.Redis;
using Lib.Utils;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.OutputCaching.StackExchangeRedis;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Service.HomePage.IService;
using Service.HomePage.Service;
using Services.Common.IService;
using Services.Common.Models;
using Services.Common.Service;
using StackExchange.Redis;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Configuration;
using System.Net.Mime;
using System.Reflection;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
// Cấu hình DI Container để kiểm tra lỗi đăng ký service ngay khi Build
builder.Host.UseDefaultServiceProvider(options =>
{
    // Kiểm tra xem các Service có bị lỗi "quên đăng ký" không
    options.ValidateOnBuild = true;

    // Kiểm tra xem Scoped service có bị inject nhầm vào Singleton không (tránh memory leak)
    options.ValidateScopes = true;
});
Config.configuration = builder.Configuration;

builder.Configuration.AddJsonFile(ConfigMapFileProvider.FromRelativePath("config"),
           builder.Environment.IsDevelopment() ? "appsettings.Development.json" : "appsettings.json",
           optional: true,
           reloadOnChange: true);

builder.AddServiceDefaults();
if ((builder.Configuration.GetValue<bool?>("Ticket:Aspire:Enabled") ?? builder.Configuration.GetValue<bool>("Ticket:Aspire:Enabled")))
{
    builder.Configuration.AddEnvironmentVariables();
}

builder.AddLocalDevelopment();
builder.Services.AddProblemDetails();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddControllers().AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = null)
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


builder.Configuration["Jwt:Key"] = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
builder.AddAuthenticationCustom();
builder.Services.AddAuthorization();
builder.Services.AddApiVersioning(opt =>
{
    opt.AssumeDefaultVersionWhenUnspecified = true;
    opt.DefaultApiVersion = new ApiVersion(1, 0);
    opt.ReportApiVersions = true;
});

builder.Services.AddSwaggerGenCustom();

builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IHomePageService, HomePageService>();
builder.Services.AddScoped<IRecruitmentService, RecruitmentService>();
APIClient.Ticket.CDN.ApiClientExtensions.AddTicketAPIsCDNClients(builder);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor;
    options.ForwardLimit = 1;
    // ASP.NET retains its loopback defaults; remote Web hosts must be explicitly trusted.
    foreach (var proxy in builder.Configuration.GetSection("Ticket:Recruitment:TrustedWebProxies").Get<string[]>() ?? [])
    {
        options.KnownProxies.Add(System.Net.IPAddress.Parse(proxy));
    }
});
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddScoped<IAccessTokenService, AccessTokenService>();
if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled") && builder.Environment.IsDevelopment())
{
    builder.Services.AddScoped<ILocalCustomerAuthDAO, LocalCustomerAuthDAOImpl>();
    builder.Services.AddScoped<ILocalCustomerAuthService, LocalCustomerAuthService>();
    builder.Services.AddSingleton<LocalCustomerLoginLimiter>();
    builder.Services.AddScoped<ILocalBookingDAO, LocalBookingDAOImpl>();
    builder.Services.AddScoped<ILocalBookingService, LocalBookingService>();
    builder.Services.AddScoped<ILocalOrderDAO, LocalOrderDAOImpl>();
    builder.Services.AddScoped<ILocalOrderService, LocalOrderService>();
    if (builder.Configuration.GetValue<bool>("Ticket:Local:SeatHoldsEnabled") && builder.Configuration.GetValue<bool>("Ticket:Local:VnpayOfflineEnabled"))
    {
        // Hosting request-start logs include query strings, which contain signed notifications.
        builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
        var settingsPath = builder.Configuration["Ticket:Local:DatabaseConfigPath"] ?? throw new InvalidOperationException("Missing local settings path.");
        var keyDirectory = Path.GetDirectoryName(settingsPath) ?? throw new InvalidOperationException("Invalid local settings path.");
        var keyPath = Path.Combine(keyDirectory, "vnpay-offline.key");
        builder.Services.AddSingleton(new Lib.Utils.Payments.VnpayProtocol(Convert.FromBase64String(File.ReadAllText(keyPath).Trim())));
        var autoIssue = builder.Configuration.GetValue<bool>("Ticket:Local:VnpayAutoIssueEnabled");
        builder.Services.AddScoped<ILocalVnpayDAO>(services => new LocalVnpayDAOImpl(services.GetRequiredService<IMySQLHelperFactory>(), autoIssue));
        builder.Services.AddScoped<ILocalVnpayService, LocalVnpayService>();
    }
    if (builder.Configuration.GetValue<bool>("Ticket:Local:SeatHoldsEnabled"))
    {
        builder.Services.AddSingleton<LocalSeatHoldWorker>();
        builder.Services.AddHostedService(services => services.GetRequiredService<LocalSeatHoldWorker>());
        var sepayLive = builder.Configuration.GetValue<bool>("Ticket:Local:SepayLiveEnabled");
        if (sepayLive)
        {
            if (builder.Configuration.GetValue<bool>("Ticket:Local:VnpayOfflineEnabled"))
                throw new InvalidOperationException("Use SePay live separately from VNPAY offline.");
            builder.Services.AddScoped<LocalVietQrDAOImpl>();
            builder.Services.AddScoped<LocalVietQrService>();
            var accountId = builder.Configuration["Ticket:Local:Sepay:AccountId"];
            var vaId = builder.Configuration["Ticket:Local:Sepay:VirtualAccountId"];
            var payee = builder.Configuration["Ticket:Local:Sepay:Payee"];
            var token = builder.Configuration["Ticket:Local:Sepay:Token"];
            if (!LocalSepayReadClient.IsIdentifier(accountId) || !LocalSepayReadClient.IsIdentifier(vaId)
                || payee == null || !LocalVietQrPayload.IsMbPayee(payee)
                || string.IsNullOrWhiteSpace(token) || token.Any(c => c <= ' ' || c > '~'))
                throw new InvalidOperationException("Complete local SePay credentials and VA settings are required.");
            builder.Services.AddSingleton(new LocalSepayAccount(accountId!, vaId!, payee));
            builder.Services.AddSingleton(_ => new LocalSepayReadClient(new HttpClient(new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseProxy = false,
                UseCookies = false
            })
            {
                Timeout = TimeSpan.FromSeconds(10),
                MaxResponseContentBufferSize = 512 * 1024
            }, token));
            builder.Services.AddSingleton<LocalSepayLiveWorker>();
            builder.Services.AddHostedService(services => services.GetRequiredService<LocalSepayLiveWorker>());
        }
    }
}
builder.Services.AddMySQLHelperFactory()
    .AddDAO<ITicketDAO, TicketDAOImpl>()
    .AddDAO<IUserDAO, UserDAOImpl>()
    .AddDAO<IHomePageDAO, HomePageDAOImpl>()
    .AddDAO<IPartnerDAO, PartnerDAOImpl>()
    .BuildRegistry();

builder.AddLibraryAPIsClients();

var redisOption1 = RedisServiceExtensions.GetConnectionOptions(builder.Configuration);
builder.Services.AddRedisPoolManager(options =>
{
    options.Add(RedisConnectionPoolName.Default, redisOption1);
});

#region Cấu hình OutputCache sử dụng Redis
builder.Services.AddCustomOutputCache(builder.Configuration);
#endregion

var app = builder.Build();
app.UseLocalDevelopment();

app.UseConfigureExceptionHandler();
app.UsePathBase(Config.configuration.GetSection("PathBase").Value);
app.UseWhen(context => context.Request.Path.Value?.EndsWith("/SubmitCareerApplication", StringComparison.OrdinalIgnoreCase) == true,
    branch => branch.UseForwardedHeaders());
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("../swagger/v1.0/swagger.json", "v1.0");
});
app.UseHttpsRedirection();
app.UseRouting();
app.UseOutputCache();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapDefaultEndpoints();
app.Run();
