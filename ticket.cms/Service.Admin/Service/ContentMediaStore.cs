using Lib.Redis;
using StackExchange.Redis;

namespace Service.Admin.Service;

public interface IContentMediaStore
{
    Task<string?> Read(string key);
    Task<bool> CompareExchange(string key, string? expected, string value);
}

public sealed class ContentMediaStore(IRedisPoolManager pool) : IContentMediaStore
{
    public async Task<string?> Read(string key)
    {
        var database = await pool.GetDatabase();
        var value = await database.StringGetAsync(key, CommandFlags.DemandMaster);
        return value.IsNull ? null : value.ToString();
    }

    public async Task<bool> CompareExchange(string key, string? expected, string value)
    {
        var database = await pool.GetDatabase();
        var transaction = database.CreateTransaction();
        transaction.AddCondition(expected == null ? Condition.KeyNotExists(key) : Condition.StringEqual(key, expected));
        var write = transaction.StringSetAsync(key, value);
        bool committed = await transaction.ExecuteAsync();
        if (!committed)
        {
            return false;
        }
        return await write;
    }
}
