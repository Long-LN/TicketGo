namespace APIs.AppCheckIn.Helpers;

public sealed class LocalGateLoginLimiter
{
    private readonly Dictionary<string, (DateTimeOffset Start, int Count)> attempts = new(StringComparer.Ordinal);
    private readonly object sync = new();
    public bool Allow(string username, string address)
    {
        var now = DateTimeOffset.UtcNow;
        // Both account and source budgets apply; varying one cannot bypass the other.
        var keys = new[] { "u:" + username.Trim().ToUpperInvariant(), "ip:" + address };
        lock (sync)
        {
            foreach (var key in attempts.Where(item => now - item.Value.Start >= TimeSpan.FromMinutes(15)).Select(item => item.Key).ToArray()) attempts.Remove(key);
            if (keys.Any(key => attempts.TryGetValue(key, out var value) && value.Count >= 5) || attempts.Count > 10000) return false;
            foreach (var key in keys)
            {
                if (attempts.TryGetValue(key, out var value)) attempts[key] = (value.Start, value.Count + 1);
                else attempts[key] = (now, 1);
            }
            return true;
        }
    }

    public void Succeeded(string username, string address)
    {
        lock (sync)
        {
            attempts.Remove("u:" + username.Trim().ToUpperInvariant());
            var key = "ip:" + address;
            if (attempts.TryGetValue(key, out var value))
            {
                // Release this successful reservation; retain the IP's other
                // failed/in-flight attempts until the existing window expires.
                if (value.Count <= 1) attempts.Remove(key);
                else attempts[key] = (value.Start, value.Count - 1);
            }
        }
    }
}
