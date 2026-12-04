using Identity.WebTicket;

namespace WEB.Ticket.Helpers
{
    public static class ConfigureAppContextMiddleWareExtention
    {
        public static void UseConfigureAppContext(this IApplicationBuilder app)
        {
            Identity.WebTicket.AppContext.Configure(app.ApplicationServices.GetRequiredService<IHttpContextAccessor>());
        }
    }
}
