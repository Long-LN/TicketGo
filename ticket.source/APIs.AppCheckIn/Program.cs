using APIClient.LibraryAPIs;
using APIs.AppCheckIn.Helpers;
using APIs.AppCheckIn.Middleware;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DAOImpl;
using MySQLHelpers;
using Lib.Redis;
using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using Service.AppCheckIn.Interfaces;
using Service.AppCheckIn.Services;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Net.Mime;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateOnBuild = true;
    options.ValidateScopes = true;
});
Config.configuration = builder.Configuration;

builder.Configuration.AddJsonFile(ConfigMapFileProvider.FromRelativePath("config"),
           builder.Environment.IsDevelopment() ? "appsettings.Development.json" : "appsettings.json",
           optional: true,
           reloadOnChange: true);

builder.AddServiceDefaults();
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
        Title = $"APIs Ticket",
        Description = "List of APIs Ticket",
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

builder.Services.AddScoped<IGateWebService, GateWebService>();
if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled") && builder.Environment.IsDevelopment())
{
    builder.Services.AddScoped<ILocalGateDAO, LocalGateDAOImpl>();
    builder.Services.AddScoped<ILocalGateService, LocalGateService>();
    builder.Services.AddSingleton<LocalGateLoginLimiter>();
}
builder.Services.AddMySQLHelperFactory()
    .AddDAO<IGateWebDAO, GateWebDAOImpl>()
    .AddDAO<IPartnerOrderDAO, PartnerOrderDAOImpl>()
    .BuildRegistry();

builder.AddLibraryAPIsClients();

var redisOption1 = RedisServiceExtensions.GetConnectionOptions(builder.Configuration);
builder.Services.AddRedisPoolManager(options =>
{
    options.Add(RedisConnectionPoolName.Default, redisOption1);
});


var app = builder.Build();
app.UseLocalDevelopment();

app.UseConfigureExceptionHandler();
app.UsePathBase(Config.configuration.GetSection("PathBase").Value);
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("../swagger/v1.0/swagger.json", "v1.0");
});
app.UseHttpsRedirection();
app.UseRouting();
if (builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
{
    app.Use(async (context, next) =>
    {
        if (context.Request.Path == "/health" || context.Request.Path == "/alive" ||
            (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Ticket:Local:GateEnabled") && context.Request.Path.StartsWithSegments("/v1.0/local-gate")))
            await next();
        else
        {
            context.Response.StatusCode = 503;
            await context.Response.WriteAsJsonAsync(new DataResponsive().returnData(-99, "Local legacy gate is unavailable."));
        }
    });
}
else app.UseMiddleware<GateAuthMiddleware>();
app.MapControllers();
app.MapDefaultEndpoints();
app.Run();
