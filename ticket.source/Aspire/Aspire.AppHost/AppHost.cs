var builder = DistributedApplication.CreateBuilder(args);

var apiService = builder.AddProject<Projects.APIs_HomePage>("apihome", launchProfileName: "http")
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = null;
    })
    .WithEnvironment("Ticket__Aspire__Enabled", "true")
    .WithHttpHealthCheck("/health");

var signalRService = builder.AddProject<Projects.SignalRHub_Ticket>("hub", launchProfileName: "http")
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = null;
    })
    .WithEnvironment("Ticket__Aspire__Enabled", "true")
    .WithEnvironment("AppSettings__HomePageApiUrl", $"{apiService.GetEndpoint("http")}/apis-home/")
    .WithHttpHealthCheck("/health")
    .WithReference(apiService)
    .WaitFor(apiService);

var webhomepage = builder.AddProject<Projects.WEB_Ticket>("webhomepage", launchProfileName: "http")
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = null;
    })
    .WithEnvironment("Ticket__Aspire__Enabled", "true")
    .WithEnvironment("APIClient__TicketHomePage", $"{apiService.GetEndpoint("http")}/apis-home/")
    .WithEnvironment("AppSettings__SignalRHubUrl", signalRService.GetEndpoint("http"))
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(apiService)
    .WithReference(signalRService)
    .WaitFor(apiService)
    .WaitFor(signalRService);

apiService.WithEnvironment("AppSettings__TICKET_WEB_URL", webhomepage.GetEndpoint("http"));

var apiServiceCheckIn = builder.AddProject<Projects.APIs_AppCheckIn>("apicheckin")
    .WithHttpHealthCheck("/health");

builder.AddProject<Projects.WEB_CheckIn>("webcheckin")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(apiServiceCheckIn)
    .WaitFor(apiServiceCheckIn);

builder.Build().Run();



