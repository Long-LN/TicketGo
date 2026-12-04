using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WEB.Ticket.Helpers;
using Xunit;

namespace WebSecurityChecks;

public class LocalErrorHandlingTests
{
    [Theory]
    [InlineData("/missing-page")]
    [InlineData("/lien-he")]
    [InlineData("/missing.css")]
    public async Task Local_missing_routes_keep_404_without_redirect(string path)
    {
        using var services = CreateServices("true");
        var builder = new ApplicationBuilder(services);
        builder.UseConfigureExceptionHandlerWithViews();
        builder.Run(context =>
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        });
        var context = CreateContext(services, path);

        await builder.Build()(context);

        Assert.Equal(404, context.Response.StatusCode);
        Assert.False(context.Response.Headers.ContainsKey("Location"));
    }

    [Theory]
    [InlineData("false")]
    [InlineData(null)]
    public async Task Nonlocal_missing_page_keeps_existing_redirect(string? local)
    {
        using var services = CreateServices(local);
        var builder = new ApplicationBuilder(services);
        builder.UseConfigureExceptionHandlerWithViews();
        builder.Run(context =>
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        });
        var context = CreateContext(services, "/missing-page");

        await builder.Build()(context);

        Assert.Equal(302, context.Response.StatusCode);
        Assert.Equal("https://localhost/", context.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task Local_exception_keeps_500_without_redirect_or_exception_payload()
    {
        using var services = CreateServices("true");
        var builder = new ApplicationBuilder(services);
        builder.UseConfigureExceptionHandlerWithViews();
        builder.Run(_ => throw new InvalidOperationException("synthetic-private-error-marker"));
        var context = CreateContext(services, "/failing-request");

        await builder.Build()(context);
        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();

        Assert.Equal(500, context.Response.StatusCode);
        Assert.False(context.Response.Headers.ContainsKey("Location"));
        Assert.DoesNotContain("synthetic-private-error-marker", body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.False(string.IsNullOrWhiteSpace(body));
    }

    [Theory]
    [InlineData(403)]
    [InlineData(503)]
    public async Task Local_failures_preserve_status_without_redirect(int status)
    {
        using var services = CreateServices("true");
        var builder = new ApplicationBuilder(services);
        builder.UseConfigureExceptionHandlerWithViews();
        builder.Run(context =>
        {
            context.Response.StatusCode = status;
            return Task.CompletedTask;
        });
        var context = CreateContext(services, "/request");

        await builder.Build()(context);

        Assert.Equal(status, context.Response.StatusCode);
        Assert.False(context.Response.Headers.ContainsKey("Location"));
    }

    private static ServiceProvider CreateServices(string? local)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ticket:Local:Enabled"] = local
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.AddMetrics();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(new DiagnosticListener("Microsoft.AspNetCore"));
        services.AddSingleton<DiagnosticSource>(provider => provider.GetRequiredService<DiagnosticListener>());
        return services.BuildServiceProvider();
    }

    private static DefaultHttpContext CreateContext(IServiceProvider services, string path)
    {
        var context = new DefaultHttpContext { RequestServices = services };
        context.Request.Path = path;
        context.Request.Method = "GET";
        context.Response.Body = new MemoryStream();
        return context;
    }
}
