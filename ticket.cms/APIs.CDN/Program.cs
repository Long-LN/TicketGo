using System.Net.Mime;
using System.Text;
using APIs.CDN.Helper;
using AspireApp.ServiceDefaults;
using Lib.Redis;
using Lib.Utils;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Builder.Extensions;
using Microsoft.AspNetCore.Mvc;
using Minio;
using Minio.DataModel.Args;
using Minio.DataModel.Notification;
using Minio.Helper;
using Service.CDN.IService;
using Service.CDN.Service;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.  
var configuration = builder.Configuration;
Config.configuration = configuration;
builder.Configuration.AddJsonFile(APIs.CDN.Helper.ConfigMapFileProvider.FromRelativePath("config"),
           builder.Environment.IsDevelopment() ? "appsettings.Development.json" : "appsettings.json",
           optional: true,
           reloadOnChange: false);

builder.AddServiceDefaults();
builder.Configuration.AddEnvironmentVariables();
builder.AddLocalDevelopment();
builder.Services.AddProblemDetails();
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = null)
   .ConfigureApiBehaviorOptions(options =>
   {
       options.SuppressModelStateInvalidFilter = true;
       options.InvalidModelStateResponseFactory = actionContext =>
       {
           var result = new ValidationFailedResult(actionContext.ModelState);
           result.ContentTypes.Add(MediaTypeNames.Application.Json);
           result.ContentTypes.Add(MediaTypeNames.Application.Xml);
           return result;
       };
   });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddDocumentAPI("Ticket CDN", "Local media API");
builder.Services.AddApiVersioning(o =>
{
    o.AssumeDefaultVersionWhenUnspecified = true;
    o.DefaultApiVersion = new ApiVersion(1, 0);
    o.ReportApiVersions = true;
});
builder.Services.AddSingleton(_ =>
{
    var builder = new MinioClient()
        .WithEndpoint(configuration.GetSection("Minio:Endpoint").Get<string>())
        .WithCredentials(configuration.GetSection("Minio:AccessKey").Get<string>(), configuration.GetSection("Minio:SecretKey").Get<string>())
        .WithSSL(configuration.GetSection("Minio:Secure").Get<bool>());
    return builder.Build();
});
builder.Services.AddHttpClient();

builder.Services.AddScoped<ICDNService, CDNService>();

var app = builder.Build();
app.UseLocalDevelopment();
app.UsePathBase(configuration.GetSection("PathBase").Value);
app.UseConfigureExceptionHandler();
app.UseCors();
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("../swagger/v1.0/swagger.json", "v1.0");
});

app.UseRouting();
app.UseHttpsRedirection();
app.UseAuthentication();
app.MapControllers();
app.MapDefaultEndpoints();
app.Run();
