using APIClient.TicketAPIs.HomePage.Delegating;
using Microsoft.Extensions.Configuration;
using APIClient.TicketAPIs.HomePage.APIClient;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Reflection;

namespace APIClient.TicketAPIs.HomePage
{
    public static class ApiClientExtensions
    {
        public static IServiceCollection AddTicketAPIsHomePageClients(
            this IHostApplicationBuilder host)
        {
            host.Services.AddTransient<AuthenticationHandler>();
            var assembly = typeof(ApiClientExtensions).Assembly;
            var clientTypes = assembly.GetTypes()
                .Where(t =>
                    !t.IsAbstract &&
                    typeof(IApiClient).IsAssignableFrom(t) &&
                    typeof(IHttpClientConfigurable).IsAssignableFrom(t)
                );
            foreach (var type in clientTypes)
            {
                var serviceType = type.GetInterfaces()
                    .FirstOrDefault(i => i != typeof(IApiClient) && i != typeof(IHttpClientConfigurable));

                var clientName = serviceType.FullName!;

                var clientBuilder = host.Services.AddHttpClient(clientName, (sp, client) =>
                {
                    var cfg = (IHttpClientConfigurable)
                        ActivatorUtilities.CreateInstance(sp, type);

                    cfg.Configure(client, host.Configuration);
                }).AddHttpMessageHandler<AuthenticationHandler>();

                if (type == typeof(RecruitmentClient))
                {
#pragma warning disable EXTEXP0001
                    clientBuilder.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
                }

                host.Services.AddScoped(serviceType, sp =>
                {
                    var factory = sp.GetRequiredService<IHttpClientFactory>();
                    var httpClient = factory.CreateClient(clientName);

                    return ActivatorUtilities.CreateInstance(sp, type, httpClient);
                });
            }

            var contentClientBuilder = host.Services.AddHttpClient(HomePageClient.ContentClientName, (sp, client) =>
            {
                var cfg = ActivatorUtilities.CreateInstance<HomePageClient>(sp, client);
                cfg.Configure(client, host.Configuration);
            })
                .AddHttpMessageHandler<AuthenticationHandler>();
#pragma warning disable EXTEXP0001 // RemoveAllResilienceHandlers is experimental in the pinned 9.9.0 package.
            contentClientBuilder
                .RemoveAllResilienceHandlers()
                .AddStandardResilienceHandler(options =>
                {
                    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(20);
                    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(25);
                    options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(40);
                    // Retrying this POST would repeat all aggregate queries and amplify a slow dependency.
                    options.Retry.DisableFor(HttpMethod.Post);
                });
#pragma warning restore EXTEXP0001
            // Standard resilience sets HttpClient.Timeout to infinite; set this after registering the handler.
            // The API has a 10s aggregate budget; allow query cancellation and response transfer to finish.
            contentClientBuilder.ConfigureHttpClient(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(25);
            });

            return host.Services;
        }
    }

    internal interface IApiClient
    {

    }

    internal interface IHttpClientConfigurable
    {
        void Configure(HttpClient client, IConfiguration configuration);
    }
}
