namespace APIs.HomePage.Helpers;

// Local, single-process failure budget; not a distributed production rate limiter.
public sealed class LocalCustomerLoginLimiter
{
    private readonly Dictionary<string, (int Failures, DateTime Until)> entries = new();
    private readonly object sync = new();

    public bool TryEnter(string key)
    {
        lock (sync)
        {
            var now = DateTime.UtcNow;
            foreach (var expired in entries.Where(pair => pair.Value.Until <= now).Select(pair => pair.Key).ToList())
            {
                entries.Remove(expired);
            }
            if (!entries.TryGetValue(key, out var entry))
            {
                if (entries.Count >= 4096)
                {
                    return false;
                }
                entry = (0, now.AddMinutes(15));
            }
            if (entry.Failures >= 5)
            {
                return false;
            }
            // Reserve the attempt before awaiting PBKDF2 to bound concurrent guesses too.
            entries[key] = (entry.Failures + 1, entry.Until);
            return true;
        }
    }

    public void Succeeded(string key)
    {
        lock (sync)
        {
            entries.Remove(key);
        }
    }
}
