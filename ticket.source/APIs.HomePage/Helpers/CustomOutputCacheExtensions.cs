using Lib.Redis;
using Lib.Utils;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using StackExchange.Redis;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace APIs.HomePage.Helpers
{
    public static class CustomOutputCacheExtensions
    {
        public static IServiceCollection AddCustomOutputCache(this IServiceCollection services, IConfiguration configuration)
        {
            var redisConfig = RedisServiceExtensions.GetConnectionOptions(configuration);

            services.AddStackExchangeRedisOutputCache(options =>
            {
                options.InstanceName = "APIs.HomePage_OutputCache_";

                // Cấu hình OutputCache sử dụng native StackExchange.Redis Sentinel
                // Tránh sử dụng IRedisPoolManager vì nó sẽ Dispose connection khi switch-master
                var configurationOptions = new ConfigurationOptions
                {
                    ServiceName = redisConfig.UseSentinel ? redisConfig.MasterName : null,
                    Password = redisConfig.Password,
                    AbortOnConnectFail = false,
                    AllowAdmin = true,
                    ConnectTimeout = 500, // Đặt timeout thấp để failover ngay về DB
                    SyncTimeout = 500,
                    AsyncTimeout = 500
                };

                if (redisConfig.UseSentinel && redisConfig.SentinelHosts != null)
                {
                    foreach (var host in redisConfig.SentinelHosts)
                    {
                        configurationOptions.EndPoints.Add(host);
                    }
                }
                else if (!string.IsNullOrEmpty(redisConfig.ConnectionString))
                {
                    configurationOptions.EndPoints.Add(redisConfig.ConnectionString);
                }

                options.ConfigurationOptions = configurationOptions;
            });

            // Chèn Proxy chống lỗi cho Redis OutputCacheStore
            var storeDescriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IOutputCacheStore));
            if (storeDescriptor != null)
            {
                services.Remove(storeDescriptor);
                services.AddSingleton<IOutputCacheStore>(sp =>
                {
                    var originalStore = (IOutputCacheStore)Microsoft.Extensions.DependencyInjection.ActivatorUtilities.CreateInstance(sp, storeDescriptor.ImplementationType);
                    return new SafeRedisOutputCacheStore(originalStore, sp.GetRequiredService<ILogger<SafeRedisOutputCacheStore>>());
                });
            }

            services.AddOutputCache(options =>
            {
                options.AddPolicy("PublicCache", CustomOutputCachePolicy.Instance);
            });

            return services;
        }
    }

    public class SafeRedisOutputCacheStore : IOutputCacheStore
    {
        private readonly IOutputCacheStore _innerStore;
        private readonly ILogger<SafeRedisOutputCacheStore> _logger;

        public SafeRedisOutputCacheStore(IOutputCacheStore innerStore, ILogger<SafeRedisOutputCacheStore> logger)
        {
            _innerStore = innerStore;
            _logger = logger;
        }

        public async ValueTask EvictByTagAsync(string tag, CancellationToken cancellationToken)
        {
            try
            {
                await _innerStore.EvictByTagAsync(tag, cancellationToken);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, $"[SafeRedisOutputCacheStore] Lỗi kết nối Redis khi cố gắng xoá cache tag {tag}. Bỏ qua lỗi.");
            }
        }

        public async ValueTask<byte[]> GetAsync(string key, CancellationToken cancellationToken)
        {
            try
            {
                return await _innerStore.GetAsync(key, cancellationToken);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, $"[SafeRedisOutputCacheStore] Lỗi kết nối Redis API khi lấy cache-key {key}. Bỏ qua cache.");
                return null;
            }
        }

        public async ValueTask SetAsync(string key, byte[] value, string[] tags, TimeSpan validFor, CancellationToken cancellationToken)
        {
            try
            {
                await _innerStore.SetAsync(key, value, tags, validFor, cancellationToken);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, $"[SafeRedisOutputCacheStore] Lỗi kết nối Redis API khi ghi cache-key {key}. Bỏ qua lỗi.");
            }
        }
    }

    public sealed class CustomOutputCachePolicy : IOutputCachePolicy
    {
        public static readonly CustomOutputCachePolicy Instance = new();

        private CustomOutputCachePolicy()
        {
        }

        async ValueTask IOutputCachePolicy.CacheRequestAsync(
            OutputCacheContext context,
            CancellationToken cancellationToken)
        {
            // CMS local acceptance must observe the data saved by the preceding request.
            var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
            if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                context.EnableOutputCaching = false;
                context.AllowCacheLookup = false;
                context.AllowCacheStorage = false;
                context.AllowLocking = false;
                return;
            }
            var attemptOutputCaching = AttemptOutputCaching(context);
            context.EnableOutputCaching = true;
            context.AllowCacheLookup = attemptOutputCaching;
            context.AllowCacheStorage = attemptOutputCaching;
            context.AllowLocking = true;

            // Vary by any query by default
            context.CacheVaryByRules.QueryKeys = "*";

            // Xử lý nạp Body vào CacheKey nếu phương thức là POST
            if (HttpMethods.IsPost(context.HttpContext.Request.Method))
            {
                var request = context.HttpContext.Request;
                request.EnableBuffering();
                request.Body.Position = 0;

                using (var reader = new StreamReader(request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true))
                {
                    var bodyContent = await reader.ReadToEndAsync(cancellationToken);
                    request.Body.Position = 0; // Quay về đầu stream cho process chính chạy

                    if (!string.IsNullOrEmpty(bodyContent))
                    {
                        using var sha256 = SHA256.Create();
                        var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(bodyContent));
                        var hash = System.Convert.ToBase64String(hashBytes);

                        context.CacheVaryByRules.VaryByValues.Add("RequestBody", hash);
                    }
                }
            }
        }

        ValueTask IOutputCachePolicy.ServeFromCacheAsync(
            OutputCacheContext context,
            CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }

        ValueTask IOutputCachePolicy.ServeResponseAsync(
            OutputCacheContext context,
            CancellationToken cancellationToken)
        {
            var response = context.HttpContext.Response;

            // Verify existence of cookie headers
            if (!StringValues.IsNullOrEmpty(response.Headers.SetCookie))
            {
                context.AllowCacheStorage = false;
                return ValueTask.CompletedTask;
            }

            // Check response code
            if (response.StatusCode != StatusCodes.Status200OK)
            {
                context.AllowCacheStorage = false;
                return ValueTask.CompletedTask;
            }

            return ValueTask.CompletedTask;
        }

        private static bool AttemptOutputCaching(OutputCacheContext context)
        {
            // Check if the current request fulfills the requirements
            // to be cached
            var request = context.HttpContext.Request;

            // Verify the method
            if (!HttpMethods.IsGet(request.Method) &&
                !HttpMethods.IsHead(request.Method) &&
                !HttpMethods.IsPost(request.Method))
            {
                return false;
            }

            // Mặc định của .NET là không cache nếu có header Authorization.
            // Ở đây ta bypass check Authorization Header để cho phép cache các request public
            // (Như lấy Banner, Contact...dù Client có đính kèm Bearer token)

            return true;
        }
    }
}
