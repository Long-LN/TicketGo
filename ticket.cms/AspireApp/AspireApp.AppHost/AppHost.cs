using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

var builder = DistributedApplication.CreateBuilder(args);
var local = TicketLocalMode.Resolve(builder.Configuration[TicketLocalMode.Key], builder.Configuration[TicketLocalMode.LegacyKey]);
var localDatabaseSettings = Path.GetFullPath(Path.Combine(builder.AppHostDirectory,
    "..", "..", "Local", "Database", ".runtime", "database.settings.json"));
if (local)
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("Local Aspire requires Development.");
    }
    if (!File.Exists(localDatabaseSettings))
    {
        throw new InvalidOperationException("Verified local database settings are required. Run Local/Start-AspireLocal.ps1.");
    }
}

var apiService = builder.AddProject<Projects.APIs_Admin>("apis-admin", launchProfileName: "http")
    .WithHttpHealthCheck("/health");

var apiCDNService = builder.AddProject<Projects.APIs_CDN>("apis-cdn", launchProfileName: "http")
    .WithHttpHealthCheck("/health");

// CDN is needed for cleanup, not for starting Admin read APIs.
apiService.WithEnvironment("APIClient__TicketAPIsCDN", apiCDNService.GetEndpoint("http"))
    .WithEnvironment("URLs__APIsCDN", apiCDNService.GetEndpoint("http"))
    .WithReference(apiCDNService);

var cms = builder.AddProject<Projects.CMS>("cms", launchProfileName: "http")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(apiService)
    .WithReference(apiCDNService)
    .WithEnvironment("APIClient__TicketAPIsAdmin", apiService.GetEndpoint("http"))
    .WithEnvironment("APIClient__TicketAPIsCDN", apiCDNService.GetEndpoint("http"))
    .WithEnvironment("URLs__APIsCDN", apiCDNService.GetEndpoint("http"))
    .WaitFor(apiService)
    .WaitFor(apiCDNService);

if (local)
{
    foreach (var resource in new[] { apiService, apiCDNService, cms })
    {
        resource.WithEnvironment("Ticket__Local__Enabled", "true")
            .WithEnvironment("Ticket__Local__DatabaseConfigPath", localDatabaseSettings)
            .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
            .WithEnvironment("DOTNET_ENVIRONMENT", "Development");
    }
    // Local application settings use these stable proxy URLs for API calls and media.
    apiService.WithEndpoint("http", endpoint => { endpoint.Port = 5611; });
    apiCDNService.WithEndpoint("http", endpoint => { endpoint.Port = 5612; });
    cms.WithEndpoint("http", endpoint => { endpoint.Port = 5610; });
}

builder.Build().Run();
