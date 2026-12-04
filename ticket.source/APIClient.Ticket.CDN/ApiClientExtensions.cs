using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Reflection;
using Microsoft.Extensions.Http.Resilience;

namespace APIClient.Ticket.CDN
{
    public static class ApiClientExtensions
    {
        public static IServiceCollection AddTicketAPIsCDNClients(
            this IHostApplicationBuilder host)
        {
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
                    .Single(i => i != typeof(IApiClient) && i != typeof(IHttpClientConfigurable));

                var clientName = serviceType.FullName!;

                var clientBuilder = host.Services.AddHttpClient(clientName, (sp, client) =>
                {
                    var cfg = (IHttpClientConfigurable)
                        ActivatorUtilities.CreateInstance(sp, type);

                    cfg.Configure(client, host.Configuration);
                });

#pragma warning disable EXTEXP0001
                clientBuilder.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

                host.Services.AddScoped(serviceType, sp =>
                {
                    var factory = sp.GetRequiredService<IHttpClientFactory>();
                    var httpClient = factory.CreateClient(clientName);

                    return ActivatorUtilities.CreateInstance(sp, type, httpClient);
                });
            }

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
