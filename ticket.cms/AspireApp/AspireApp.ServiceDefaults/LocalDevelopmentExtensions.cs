using Lib.Utils;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AspireApp.ServiceDefaults;

public static class LocalDevelopmentExtensions
{
    public static TBuilder AddLocalDevelopment<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        var configuration = builder.Configuration;
        configuration[TicketLocalMode.Key] = "true";
        var environmentEnabled = TicketLocalMode.IsEnabledInEnvironment();
        var enabled = TicketLocalMode.Resolve(configuration[TicketLocalMode.Key], configuration[TicketLocalMode.LegacyKey])
            || environmentEnabled;
        if (!enabled)
        {
            return builder;
        }
        if (!builder.Environment.IsDevelopment())
        {
            throw new InvalidOperationException("Local mode requires the Development environment.");
        }

        // Apply after inherited settings; a missing local secret file must never fall back to remote DBs.
        builder.Configuration.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "config", "appsettings.Local.json"), optional: false, reloadOnChange: false);
        var databaseConfigPath = configuration["Ticket:Local:DatabaseConfigPath"]
            ?? configuration["Ticket:Local:DatabaseConfigPath"];
        if (string.IsNullOrWhiteSpace(databaseConfigPath) || !Path.IsPathFullyQualified(databaseConfigPath) || databaseConfigPath.StartsWith(@"\\"))
        {
            throw new InvalidOperationException("An absolute local database settings path is required in local mode.");
        }
        builder.Configuration.AddJsonFile(databaseConfigPath, optional: false, reloadOnChange: false);
        if (builder.Configuration["Ticket:Local:Database:Host"] != "127.0.0.1" ||
            builder.Configuration["Ticket:Local:Database:Port"] != "33407" ||
            builder.Configuration["Ticket:Local:Database:Username"] != "ticket_app" ||
            string.IsNullOrWhiteSpace(builder.Configuration["Ticket:Local:Database:Password"]))
        {
            throw new InvalidOperationException("Local database settings are missing or outside the workspace target.");
        }
        // A file loaded after startup cannot disable a local mode selected by the launcher.
        configuration[TicketLocalMode.Key] = "true";
        if (configuration[TicketLocalMode.LegacyKey] != null)
        {
            configuration[TicketLocalMode.LegacyKey] = "true";
        }
        Environment.SetEnvironmentVariable(TicketLocalMode.EnvironmentKey, "true");
        var acceptanceRunId = builder.Configuration["Ticket:Local:Acceptance:RunId"];
        var acceptanceSchema = builder.Configuration["Ticket:Local:Acceptance:Schema"];
        if (acceptanceRunId != null || acceptanceSchema != null)
        {
            if (!Guid.TryParseExact(acceptanceRunId, "N", out var runId) || acceptanceRunId != runId.ToString("N")
                || acceptanceSchema != "cms_banner_test_" + acceptanceRunId)
            {
                throw new InvalidOperationException("Invalid local acceptance database identity.");
            }
        }
        Environment.SetEnvironmentVariable("Ticket__Local__Acceptance__RunId", acceptanceRunId);
        Environment.SetEnvironmentVariable("Ticket__Local__Acceptance__Schema", acceptanceSchema);
        builder.Services.AddDataProtection()
            .SetApplicationName(builder.Environment.ApplicationName)
            .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, ".runtime", "data-protection")));
        builder.Services.AddTransient<LocalOnlyHttpHandler>();
        builder.Services.ConfigureHttpClientDefaults(http =>
        {
            http.AddHttpMessageHandler<LocalOnlyHttpHandler>();
            http.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        });
        return builder;
    }

    public static WebApplication UseLocalDevelopment(this WebApplication app)
    {
        if (app.Configuration.GetValue<bool>("Ticket:Local:Enabled"))
        {
            var disabledActions = new HashSet<string>(app.Configuration.GetSection("Ticket:Local:DisabledContentActions").Get<string[]>() ?? [], StringComparer.OrdinalIgnoreCase);
            // Also prevent remote assets, analytics, frames and browser calls from DB content.
            app.Use(async (context, next) =>
            {
                context.Response.Headers.ContentSecurityPolicy = "default-src 'self' http://localhost:* http://127.0.0.1:* ws://localhost:* ws://127.0.0.1:* data: blob:; script-src 'self' 'unsafe-inline' 'unsafe-eval'; style-src 'self' 'unsafe-inline'; form-action 'self'; base-uri 'self'; object-src 'none'";
                if (disabledActions.Contains(context.Request.Path.Value?.TrimEnd('/').Split('/').Last() ?? ""))
                {
                    context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    await context.Response.WriteAsJsonAsync(new { ResponseCode = -1, Description = "Chức năng chưa được bật trong giai đoạn DB local hiện tại.", error = "local_feature_deferred" });
                    return;
                }
                await next();
            });
        }
        return app;
    }
}

public sealed class LocalOnlyHttpHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri is not { IsAbsoluteUri: true, IsLoopback: true })
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            {
                RequestMessage = request,
                Content = JsonContent.Create(new
                {
                    ResponseCode = -1,
                    Description = "Tích hợp bên ngoài đã tắt trong chế độ local.",
                    error = "local_integration_disabled"
                })
            });
        }
        return base.SendAsync(request, cancellationToken);
    }
}
