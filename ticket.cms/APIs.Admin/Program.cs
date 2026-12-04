using APIClient.Ticket.CDN;
using APIs.Admin.Helpers;
using APIClient.LibraryAPIs;
using AspireApp.ServiceDefaults;
using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DAOImpl;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DAOImpl;
using MySQLHelpers;
using FluentAssertions.Common;
using Hangfire;
using Hangfire.Redis.StackExchange;
using Lib.Redis;
using Lib.Utils;
using Lib.Utils.Attributes;
using Lib.Utils.Helper;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.DataAnnotations;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Service.Admin.Helper;
using Service.Admin.IService;
using Service.Admin.Service;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Configuration;
using System.Net.Mime;
using System.Reflection;
using HangfireBasicAuthenticationFilter;

var builder = WebApplication.CreateBuilder(args);
Config.configuration = builder.Configuration;

builder.Configuration.AddJsonFile(APIs.Admin.Helpers.ConfigMapFileProvider.FromRelativePath("config"),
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
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.AddLibraryAPIsClients();
builder.AddTicketAPIsCDNClients();
builder.Services.AddControllers(options =>
{
    if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
    {
        options.Filters.Add<LocalAdminAuthorizationFilter>();
    }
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

    }); ;

builder.Services.AddApiVersioning(opt =>
{
    opt.AssumeDefaultVersionWhenUnspecified = true;
    opt.DefaultApiVersion = new ApiVersion(1, 0);
    opt.ReportApiVersions = true;
});

builder.Services.AddSwaggerGen(c =>
{
    c.EnableAnnotations();
    c.SwaggerDoc("v1.0", new OpenApiInfo
    {
        Version = "v1.0",
        Title = $"APIs Admin",
        Description = "List of API for CMS of application",
    });

    c.OperationFilter<RemoveVersionFromParameter>();
    c.DocumentFilter<ReplaceVersionWithExactValueInPath>();

    c.DocInclusionPredicate((version, desc) =>
    {
        if (!desc.TryGetMethodInfo(out MethodInfo methodInfo))
            return false;
        var versions = methodInfo.DeclaringType.GetCustomAttributes(true).OfType<ApiVersionAttribute>().SelectMany(attr => attr.Versions);
        var maps = methodInfo.GetCustomAttributes(true).OfType<MapToApiVersionAttribute>().SelectMany(attr => attr.Versions).ToArray();
        return versions.Any(v => $"v{v.ToString()}" == version)
        && (!maps.Any() || maps.Any(v => $"v{v.ToString()}" == version));
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
    c.CustomSchemaIds(i => i.FullName);

});
builder.Services.AddSingleton<IValidationAttributeAdapterProvider, ViValidationAttributeAdapterProvider>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IContentMediaStore, ContentMediaStore>();
builder.Services.AddScoped<Func<APIClient.Ticket.CDN.IAPIClient.IMediaClient>>(services =>
    () => services.GetRequiredService<APIClient.Ticket.CDN.IAPIClient.IMediaClient>());
builder.Services.AddScoped<IContentMediaService, ContentMediaService>();
builder.Services.AddScoped<IBannerService, BannerService>();
builder.Services.AddScoped<ISiteServiceService, SiteServiceService>();
builder.Services.AddScoped<IBusinessSectorService, BusinessSectorService>();
builder.Services.AddScoped<IStaffService, StaffService>();
builder.Services.AddScoped<ISponsorService, SponsorService>();
builder.Services.AddScoped<ISitePartnerService, SitePartnerService>();
builder.Services.AddScoped<ICapabilityService, CapabilityService>();
builder.Services.AddScoped<IContactService, ContactService>();
if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
{
    builder.Services.AddScoped<IAboutService, AboutService>();
    builder.Services.AddScoped<IAboutDAO, AboutDAOImpl>();
}
builder.Services.AddScoped<IShowService, ShowService>();
builder.Services.AddScoped<IVenueService, VenueService>();
builder.Services.AddScoped<ITicketService, TicketService>();
if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled") && builder.Environment.IsDevelopment())
{
    builder.Services.AddScoped<ILocalWebOrderDAO, LocalWebOrderDAOImpl>();
    builder.Services.AddScoped<ILocalWebOrderService, LocalWebOrderService>();
}
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IScheduleService, ScheduleService>();
if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled") && builder.Configuration.GetValue<bool>("Ticket:Local:OperationsClockEnabled"))
{
    builder.Services.AddHostedService<LocalScheduleClockService>();
}
builder.Services.AddScoped<ILocationService, LocationService>();
builder.Services.AddScoped<ISystemManageService, SystemManageService>();
builder.Services.Configure<ImageUrlOptions>(builder.Configuration.GetSection("ImageUrlOptions"));
builder.Services.Configure<TicketCancelEmailOptions>(builder.Configuration.GetSection("TicketCancelEmail"));
builder.Services.AddScoped<IItemService, ItemService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IContactSubmissionService, ContactSubmissionService>();
builder.Services.AddScoped<IVoucherService, VoucherService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddMySQLHelperFactory()
    .AddDAO<IDashboardDAO, DashboardDAOImpl>()
    .AddDAO<IBannerDAO, BannerDAOImpl>()
    .AddDAO<ISiteServiceDAO, SiteServiceDAOImpl>()
    .AddDAO<IBusinessSectorDAO, BusinessSectorDAOImpl>()
    .AddDAO<IStaffDAO, StaffDAOImpl>()
    .AddDAO<ISponsorDAO, SponsorDAOImpl>()
    .AddDAO<ISitePartnerDAO, SitePartnerDAOImpl>()
    .AddDAO<ICapabilityDAO, CapabilityDAOImpl>()
    .AddDAO<IContactDAO, ContactDAOImpl>()
    .AddDAO<IShowDAO, ShowDAOImpl>()
    .AddDAO<IVenueDAO, VenueDAOImpl>()
    .AddDAO<ITicketDAO, TicketDAOImpl>()
    .AddDAO<IReportDAO, ReportDAOImpl>()
    .AddDAO<IUserDAO, UserDAOImpl>()
    .AddDAO<IScheduleDAO, ScheduleDAOImpl>()
    .AddDAO<ILocationDAO, LocationDAOImpl>()
    .AddDAO<ISystemManageDAO, SystemManageDAOImpl>()
    .AddDAO<IItemDAO, ItemDAOImpl>()
    .AddDAO<ICategoryDAO, CategoryDAOImpl>()
    .AddDAO<IOrderDAO, OrderDAOImpl>()
    .AddDAO<IContactSubmissionDAO, ContactSubmissionDAOImpl>()
    .AddDAO<IVoucherDAO, VoucherDAOImpl>()
    .BuildRegistry();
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
builder.Services.AddScoped<ITicketCancelEmailService, TicketCancelEmailService>();
if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
{
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<IUsersDAO, UsersDAOImpl>();
    builder.Services.AddScoped<IUserRoleDAO, UserRoleDAOImpl>();
}
var redisOption1 = RedisServiceExtensions.GetConnectionOptions(builder.Configuration);
builder.Services.AddRedisPoolManager(options =>
{
    options.Add(RedisConnectionPoolName.Default, redisOption1);
});
builder.Services.AddHangfire(configuration =>
        configuration.SetDataCompatibilityLevel(CompatibilityLevel.Version_170)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
);
if (!builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
{
    builder.Services.AddHangfireServer(options =>
    {
        options.WorkerCount = Environment.ProcessorCount;
        options.SchedulePollingInterval = TimeSpan.FromSeconds(5);
    });
}

var app = builder.Build();
app.UseLocalDevelopment();
var redisPool = app.Services.GetRequiredService<IRedisPoolManager>();
var redisConnection = redisPool.GetConnection().GetAwaiter().GetResult(); // hoặc phương thức bạn có
GlobalConfiguration.Configuration.UseRedisStorage(redisConnection, new RedisStorageOptions
{
    Prefix = Assembly.GetEntryAssembly()?.GetName().Name
});
app.UsePathBase(Config.configuration.GetSection("PathBase").Value);
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("../swagger/v1.0/swagger.json", "v1.0");
});
app.UseHttpsRedirection();
app.UseRouting();
app.MapControllers();
app.MapDefaultEndpoints();
// Cấu hình Hangfire Dashboard

var username = builder.Configuration.GetSection("DashboardCredentials:Username").Value;
var password = builder.Configuration.GetSection("DashboardCredentials:Password").Value;
app.UseHangfireDashboard("/dashboard", new DashboardOptions
{
    DashboardTitle = "Merchant jobs dashboard",
    DarkModeEnabled = false,
    DisplayStorageConnectionString = false,
    IgnoreAntiforgeryToken = true,
    Authorization = new[]
    {
        new HangfireCustomBasicAuthenticationFilter
        {
            User = username,
            Pass = password
        }
    }
});
app.Run();
