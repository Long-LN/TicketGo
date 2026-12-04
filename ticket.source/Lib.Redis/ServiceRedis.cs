using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Lib.Redis
{
    public class ServiceRedis : IServiceRedis
    {
        private readonly IDatabase cache;

        public ServiceRedis(IRedisPoolManager redisPoolManager)
        {
            cache = redisPoolManager.GetDatabase().GetAwaiter().GetResult();
        }

        public async Task<T> GetAsync<T>(string key)
        {
            try
            {
                var value = await cache.StringGetAsync(key, flags: CommandFlags.PreferReplica);
                if (value.IsNullOrEmpty)
                {
                    return default;
                }
                if (typeof(T) == typeof(string))
                {
                    return (T)(object)value.ToString();
                }
                return Newtonsoft.Json.JsonConvert.DeserializeObject<T>(value);
            }
            catch (Exception)
            {
                return default;
            }
        }

        public async Task<string> StringGetAsync(string key)
        {
            try
            {
                var value = await cache.StringGetAsync(key, flags: CommandFlags.PreferReplica);
                if (value.IsNullOrEmpty)
                {
                    return null;
                }
                return value.ToString();
            }
            catch (Exception)
            {
                return null;
            }
        }

        public async Task<bool> SetAsync(string key, object value, TimeSpan? expiry = null)
        {
            string json;
            if (value is string strValue)
            {
                json = strValue;
            }
            else
            {
                json = Newtonsoft.Json.JsonConvert.SerializeObject(value);
            }
            return await cache.StringSetAsync(key, json, expiry);
        }

        public async Task<bool> StringSetAsync(string key, string value, TimeSpan? expiry = null)
        {
            return await cache.StringSetAsync(key, value, expiry);
        }

        public async Task<bool> KeyDeleteAsync(string key) => await cache.KeyDeleteAsync(key);

        public async Task<bool> KeyExistsAsync(string key) => await cache.KeyExistsAsync(key);
        public async Task<RedisValue> HashGetAsync(string key, string field) => await cache.HashGetAsync(key, field);
        public async Task<bool> HashDeleteAsync(string key, string field) => await cache.HashDeleteAsync(key, field);
        public async Task<bool> HashSetAsync(string key, string field, string value) => await cache.HashSetAsync(key, field, value);
    }

    public interface IServiceRedis
    {
        Task<T> GetAsync<T>(string key);
        Task<string> StringGetAsync(string key);
        Task<bool> SetAsync(string key, object value, TimeSpan? expiry = null);
        Task<bool> StringSetAsync(string key, string value, TimeSpan? expiry = null);
        Task<bool> KeyExistsAsync(string key);
        Task<bool> KeyDeleteAsync(string key);
        Task<bool> HashSetAsync(string key, string field, string value);
        Task<RedisValue> HashGetAsync(string key, string field);
        Task<bool> HashDeleteAsync(string key, string field);
    }
}
