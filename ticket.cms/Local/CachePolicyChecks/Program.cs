using System.Security.Cryptography;
using System.Text;
using APIs.HomePage.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

var checks = 0;
foreach (var local in new bool?[] { true, false, null })
{
    foreach (var method in new[] { "GET", "HEAD", "POST", "PUT" })
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ticket:Local:Enabled"] = local?.ToString()
        }).Build();
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(configuration).BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services };
        http.Request.Method = method;
        const string body = "{\"Limit\":4}";
        http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        var context = new OutputCacheContext { HttpContext = http };
        await ((IOutputCachePolicy)CustomOutputCachePolicy.Instance).CacheRequestAsync(context, CancellationToken.None);
        if (local == true)
        {
            if (context.EnableOutputCaching || context.AllowCacheLookup || context.AllowCacheStorage || context.AllowLocking)
            {
                throw new InvalidOperationException("Local cache flags must all be disabled.");
            }
            if (context.CacheVaryByRules.VaryByValues.ContainsKey("RequestBody") || http.Request.Body.Position != 0)
            {
                throw new InvalidOperationException("Local bypass must not consume or hash the request body.");
            }
        }
        else
        {
            var cacheable = method is "GET" or "HEAD" or "POST";
            if (!context.EnableOutputCaching || context.AllowCacheLookup != cacheable || context.AllowCacheStorage != cacheable || !context.AllowLocking)
            {
                throw new InvalidOperationException("Non-local policy flags changed.");
            }
            if (context.CacheVaryByRules.QueryKeys.Count != 1 || context.CacheVaryByRules.QueryKeys[0] != "*")
            {
                throw new InvalidOperationException("Non-local query variation changed.");
            }
            if (method == "POST")
            {
                var expected = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(body)));
                if (context.CacheVaryByRules.VaryByValues["RequestBody"] != expected || http.Request.Body.Position != 0)
                {
                    throw new InvalidOperationException("Non-local POST hash/body reset changed.");
                }
            }
        }
        checks++;
    }
}
Console.WriteLine($"PASS {checks} local/false/unset cache policy cases; no network or database access.");
