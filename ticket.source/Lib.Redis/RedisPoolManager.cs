using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Lib.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using StackExchange.Redis.MultiplexerPool;

namespace Lib.Redis
{
    public interface IRedisPoolManager
    {
        Task<IConnectionMultiplexer> GetConnection(string poolName = "default");
        Task<IDatabase> GetDatabase(string poolName = "default", int db = -1);
        IConnectionMultiplexerPool GetPool(string poolName = "default");
    }
    public class RedisPoolManager : IRedisPoolManager, IDisposable
    {
        private readonly ConcurrentDictionary<string, IConnectionMultiplexerPool> _pools = new ConcurrentDictionary<string, IConnectionMultiplexerPool>();
        private readonly IDictionary<string, RedisConnectionPoolOptions> poolConfigurations;

        public RedisPoolManager(IDictionary<string, RedisConnectionPoolOptions> options)
        {
            poolConfigurations = options;
            foreach (var option in options)
            {
                if (option.Value.UseSentinel)
                {
                    StartSentinelMonitor(option.Key, option.Value);
                }
            }
        }

        public IConnectionMultiplexerPool GetPool(string name = "default")
        {
            if (!poolConfigurations.TryGetValue(name, out var configuration))
            {
                throw new Exception($"Pool {name} is not configured yet");
            }
            var poolConfiguration = configuration != null ? configuration : new RedisConnectionPoolOptions();
            if (!poolConfiguration.UseSentinel && (string.IsNullOrEmpty(poolConfiguration.ConnectionString)))
            {
                throw new Exception($"ConnectionString in pool {name} isNullOrEmpty!");
            }

            return _pools.GetOrAdd(name, key =>
            {
                Console.WriteLine($"Creating pool for key = '{key}'");
                var config = new ConfigurationOptions();
                if (poolConfiguration.UseSentinel)
                {
                    config = ResolveMasterFromSentinel(poolConfiguration);
                }
                else
                {
                    config = ConfigurationOptions.Parse(poolConfiguration.ConnectionString);
                }

                return ConnectionMultiplexerPoolFactory.Create(
                    poolSize: poolConfiguration.PoolSize,
                    configurationOptions: config,
                    connectionSelectionStrategy: poolConfiguration.ConnectionSelectionStrategy);
            });
        }

        public async Task<IConnectionMultiplexer> GetConnection(string name = "default")
        {
            var pool = GetPool(name);
            var connectionPool = await pool.GetAsync();
            return connectionPool.Connection;
        }

        public async Task<IDatabase> GetDatabase(string name = "default", int db = -1)
        {
            var connection = await GetConnection(name);
            return connection.GetDatabase(db);
        }

        public void Dispose()
        {
            foreach (var pool in _pools.Values)
            {
                pool.Dispose();
            }
            _pools.Clear();
        }

        private void StartSentinelMonitor(string poolName, RedisConnectionPoolOptions options)
        {
            try
            {
                var config = ConfigurationOptions.Parse(string.Join(",", options.SentinelHosts));
                config.CommandMap = CommandMap.Sentinel;
                config.AllowAdmin = true;
                config.Password = options.Password;

                var sentinel = ConnectionMultiplexer.Connect(config);
                var sub = sentinel.GetSubscriber();

                sub.Subscribe(RedisChannel.Literal("+switch-master"), (channel, message) =>
                {
                    var msgParts = message.ToString().Split(' ');
                    var newMasterName = msgParts[0];

                    if (newMasterName == options.MasterName)
                    {
                        Console.WriteLine($"[RedisPoolManager] Detected master switch for pool {poolName}");

                        if (_pools.TryRemove(poolName, out var oldPool))
                        {
                            oldPool.Dispose();
                            Console.WriteLine($"[RedisPoolManager] Pool {poolName} removed and will be recreated on next use.");
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RedisPoolManager] Failed to subscribe to Sentinel{ex.Message}");
            }
        }

        private ConfigurationOptions ResolveMasterFromSentinel(RedisConnectionPoolOptions options)
        {

            try
            {
                var config = ConfigurationOptions.Parse(string.Join(",", options.SentinelHosts));
                config.CommandMap = CommandMap.Sentinel;
                config.AllowAdmin = true;
                config.Password = options.Password;

                using var sentinel = ConnectionMultiplexer.Connect(config);
                var server = sentinel.GetServer(sentinel.GetEndPoints()[0]);
                var masterInfo = server.SentinelGetMasterAddressByName(options.MasterName);
                var slaveInfo = server.SentinelGetReplicaAddresses(options.MasterName);
                var listHosts = new List<EndPoint>
                {
                    masterInfo
                };
                listHosts.AddRange(slaveInfo);
                Console.WriteLine($"[RedisPoolManager] listHosts: {string.Join(",", listHosts.Select(x => x.ToString()))}");
                var configConnect = ConfigurationOptions.Parse(string.Join(",", listHosts.Select(x => x.ToString())));
                configConnect.Password = options.Password;
                configConnect.AllowAdmin = true;
                configConnect.AbortOnConnectFail = false;
                return configConnect;
            }
            catch (Exception ex)
            {
                // Log hoặc bỏ qua sentinel host lỗi
                Console.WriteLine(ex);
            }

            throw new Exception("Could not resolve master from any Sentinel nodes.");
        }
    }

    public class RedisConnectionPoolOptions
    {
        public int PoolSize { get; set; } = 10;
        public string ConnectionString { get; set; }
        // Sentinel
        public bool UseSentinel { get; set; } = false;
        public string MasterName { get; set; }
        public string Password { get; set; }
        public List<string> SentinelHosts { get; set; } = new();

        public ConnectionSelectionStrategy ConnectionSelectionStrategy = ConnectionSelectionStrategy.RoundRobin;
    }

    public static class RedisServiceExtensions
    {
        public static RedisConnectionPoolOptions GetConnectionOptions(IConfiguration configuration)
        {
            if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                var endpoint = configuration["Ticket:Local:Redis"];
                if (!Uri.TryCreate($"redis://{endpoint}", UriKind.Absolute, out var uri) || !uri.IsLoopback)
                {
                    throw new InvalidOperationException("Local Redis must use a loopback endpoint.");
                }
                return new RedisConnectionPoolOptions
                {
                    ConnectionString = endpoint,
                    UseSentinel = false,
                    PoolSize = 2
                };
            }
            var options = configuration.GetSection("RedisConnectionPoolOptions").Get<RedisConnectionPoolOptions>() ?? new RedisConnectionPoolOptions();
            return options.Decode("Redis@LegacyPayment");
        }

        public static IServiceCollection AddRedisPoolManager(this IServiceCollection services, Action<IDictionary<string, RedisConnectionPoolOptions>> configureOptions = null)
        {
            var options = new Dictionary<string, RedisConnectionPoolOptions>();
            configureOptions?.Invoke(options);

            services.AddSingleton<IRedisPoolManager, RedisPoolManager>(_ =>
            {
                return new RedisPoolManager(options);
            });
            services.AddScoped<IServiceRedis, ServiceRedis>();
            return services;
        }
        public static RedisConnectionPoolOptions Decode(this RedisConnectionPoolOptions options, string keyDecode = "Redis@LegacyPayment")
        {
            return new RedisConnectionPoolOptions
            {
                PoolSize = options.PoolSize,
                ConnectionString = !options.UseSentinel ? Encrypt.TripleDESDecrypt(keyDecode, options.ConnectionString) : options.ConnectionString,
                UseSentinel = options.UseSentinel,
                MasterName = options.MasterName,
                Password = options.UseSentinel ? Encrypt.TripleDESDecrypt(keyDecode, options.Password) : options.Password,
                SentinelHosts = options.SentinelHosts ?? new List<string>(),
                ConnectionSelectionStrategy = options.ConnectionSelectionStrategy
            };
        }
    }
}
