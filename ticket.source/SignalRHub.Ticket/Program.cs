using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using SignalRHub.Ticket.Helpers;
using SignalRHub.Ticket.Hubs;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;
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
builder.Services.AddSignalR().AddJsonProtocol(options =>
{
    options.PayloadSerializerOptions.PropertyNamingPolicy = null;
});

builder.Services.AddCors(option =>
{
    option.AddPolicy("AllowSpecificOrigin", builder =>
    {
        var allowOrigins = configuration.GetSection("AllowOrigins").Get<string[]>() ?? new string[] { };
        builder.WithOrigins(allowOrigins)
        .SetIsOriginAllowed((host) => true)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials(); ;
    });
});
builder.Services.AddSingleton<SignalRHub.Ticket.Services.ISeatSelectionService, SignalRHub.Ticket.Services.SeatSelectionService>();
builder.Services.AddHostedService<SignalRHub.Ticket.Services.SeatSelectionBackgroundService>();
builder.Services.AddHttpClient();
if (!builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
{
    builder.Services.AddHostedService<SignalRHub.Ticket.Services.PaymentTimeoutBackgroundService>();
}

var app = builder.Build();
app.UseLocalDevelopment();
app.UsePathBase(builder.Configuration.GetSection("PathBase").Value);
app.UseHttpsRedirection();
app.UseCors("AllowSpecificOrigin");
app.MapHub<BuySeatHub>("/buyseathub");
app.MapHub<SeatSelectionHub>("/seatselectionhub");
app.MapDefaultEndpoints();
app.Run();
