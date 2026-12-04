using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Reflection;

namespace APIClient.Ticket.Admin
{
    public static class ApiClientExtensions
    {
        public static IServiceCollection AddTicketAPIsAdminClients(
            this IHostApplicationBuilder host)
        {
            var assembly = typeof(ApiClientExtensions).Assembly;
            host.Services.AddTransient<Helpers.ApiKeyHandler>();
            var local = host.Configuration.GetValue<bool>("Ticket:Local:Enabled");
            if (local)
            {
                host.Services.AddHttpContextAccessor();
                host.Services.AddTransient<Helpers.LocalAdminActorHandler>();
            }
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

                if (local)
                {
                    clientBuilder.AddHttpMessageHandler<Helpers.LocalAdminActorHandler>();
                }
                else if (type == typeof(APIClient.UserClient))
                {
                    clientBuilder.AddHttpMessageHandler<Helpers.ApiKeyHandler>();
                }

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
