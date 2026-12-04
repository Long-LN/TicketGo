using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Lib.Utils.InternalAuth;

public static class CmsActorAssertion
{
    public const string HeaderName = "X-Ticket-Cms-Actor";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);

    public static string Create(string secret, int userId, string username, string action, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32 || userId <= 0 ||
            string.IsNullOrWhiteSpace(username) || username.Length > 50 ||
            username.Any(char.IsControl) || string.IsNullOrWhiteSpace(action))
        {
            throw new ArgumentException("CMS actor assertion configuration or identity is invalid.");
        }

        var payload = new Payload(userId, username, action, now.ToUnixTimeSeconds());
        var encodedPayload = Encode(JsonSerializer.SerializeToUtf8Bytes(payload));
        var signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.ASCII.GetBytes(encodedPayload));
        return encodedPayload + "." + Encode(signature);
    }

    public static bool TryValidate(string? secret, string? assertion, string expectedAction,
        DateTimeOffset now, out string username)
    {
        return TryValidate(secret, assertion, expectedAction, now, out _, out username);
    }

    public static bool TryValidate(string? secret, string? assertion, string expectedAction,
        DateTimeOffset now, out int userId, out string username)
    {
        userId = 0;
        username = string.Empty;
        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32 ||
            string.IsNullOrWhiteSpace(assertion) || assertion.Length > 2048)
        {
            return false;
        }

        var parts = assertion.Split('.');
        if (parts.Length != 2)
        {
            return false;
        }
        try
        {
            var suppliedSignature = Decode(parts[1]);
            var expectedSignature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.ASCII.GetBytes(parts[0]));
            if (!CryptographicOperations.FixedTimeEquals(suppliedSignature, expectedSignature))
            {
                return false;
            }

            var payload = JsonSerializer.Deserialize<Payload>(Decode(parts[0]));
            var issuedAt = DateTimeOffset.FromUnixTimeSeconds(payload?.IssuedAt ?? 0);
            if (payload == null || payload.UserId <= 0 ||
                string.IsNullOrWhiteSpace(payload.Username) || payload.Username.Length > 50 ||
                payload.Username.Any(char.IsControl) ||
                !string.Equals(payload.Action, expectedAction, StringComparison.Ordinal) ||
                issuedAt > now.AddSeconds(5) || now - issuedAt > Lifetime)
            {
                return false;
            }

            userId = payload.UserId;
            username = payload.Username;
            return true;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private static string Encode(byte[] value)
    {
        return Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static byte[] Decode(string value)
    {
        return Convert.FromBase64String(
            value.Replace('-', '+').Replace('_', '/') + new string('=', (4 - value.Length % 4) % 4));
    }

    private sealed record Payload(int UserId, string Username, string Action, long IssuedAt);
}
