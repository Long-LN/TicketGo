namespace WEB.CheckIn.Helpers
{
    public static class ConfigureAppContextMiddleWareExtention
    {
        public static void UseConfigureAppContext(this IApplicationBuilder app)
        {
            AppContext.Configure(app.ApplicationServices.GetRequiredService<IHttpContextAccessor>());
        }
    }
}
