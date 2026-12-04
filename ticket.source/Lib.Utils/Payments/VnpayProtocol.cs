using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Lib.Utils.Payments;

// Local-only protocol. Issuance policy is enforced separately by the transactional provider.
public sealed record PaymentIntent(string TransactionReference, long AmountVnd, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);

public enum NotificationError
{
    None,
    InvalidPayload,
    InvalidSignature,
    WrongMerchant,
    WrongReference,
    WrongAmount
}

public sealed record VerifiedNotification(string TransactionReference, string TransactionNumber, string ResponseCode,
    string TransactionStatus, string Fingerprint, long AmountMinor, DateTimeOffset? PayDateUtc)
{
    public bool IsSuccess => ResponseCode == "00" && TransactionStatus == "00";
}

public sealed record NotificationResult(NotificationError Error, VerifiedNotification? Notification = null);

public sealed class VnpayProtocol
{
    public const string MerchantCode = "OFFLINE1";
    private const string ReturnUrl = "http://127.0.0.1:5613/thanh-toan/vnpay/return";
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private readonly byte[] signingKey;

    public VnpayProtocol(ReadOnlySpan<byte> signingKey)
    {
        if (signingKey.Length < 32)
        {
            throw new ArgumentException("An offline fixture key of at least 32 bytes is required.", nameof(signingKey));
        }
        this.signingKey = signingKey.ToArray();
    }

    public string CreatePaymentQuery(PaymentIntent intent, string? bankCode = null)
    {
        if (!IsAlphaNumeric(intent.TransactionReference, 1, 100))
        {
            throw new ArgumentException("Invalid offline transaction reference.", nameof(intent));
        }
        if (intent.AmountVnd <= 0 || intent.AmountVnd > 9_999_999_999L)
        {
            throw new ArgumentOutOfRangeException(nameof(intent), "Amount must fit VNPAY's 12 digit minor-unit field.");
        }
        // VNPAY dates have second precision; never round a hold deadline up.
        if (intent.ExpiresAt.ToUnixTimeSeconds() <= intent.CreatedAt.ToUnixTimeSeconds())
        {
            throw new ArgumentException("The original hold deadline must be after creation.", nameof(intent));
        }
        if (bankCode != null && !IsAlphaNumeric(bankCode, 3, 20))
        {
            throw new ArgumentException("Invalid bank code.", nameof(bankCode));
        }
        var fields = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Version"] = "2.1.0",
            ["vnp_Command"] = "pay",
            ["vnp_TmnCode"] = MerchantCode,
            ["vnp_Amount"] = checked(intent.AmountVnd * 100).ToString(CultureInfo.InvariantCulture),
            ["vnp_CreateDate"] = intent.CreatedAt.ToOffset(TimeSpan.FromHours(7)).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
            ["vnp_ExpireDate"] = intent.ExpiresAt.ToOffset(TimeSpan.FromHours(7)).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
            ["vnp_CurrCode"] = "VND",
            ["vnp_IpAddr"] = "127.0.0.1",
            ["vnp_Locale"] = "vn",
            ["vnp_OrderInfo"] = "Thanh toan don hang " + intent.TransactionReference,
            ["vnp_OrderType"] = "other",
            ["vnp_ReturnUrl"] = ReturnUrl,
            ["vnp_TxnRef"] = intent.TransactionReference
        };
        if (bankCode != null)
        {
            fields.Add("vnp_BankCode", bankCode);
        }
        return SignFixture(fields);
    }

    // A valid checksum is a protocol signal, never authorization to issue a ticket.
    public NotificationResult VerifyNotification(string rawQuery)
    {
        Dictionary<string, string> fields;
        try
        {
            fields = ParseQuery(rawQuery);
        }
        catch (FormatException)
        {
            return new(NotificationError.InvalidPayload);
        }
        if (!fields.Remove("vnp_SecureHash", out var hash) || hash.Length != 128 || !hash.All(char.IsAsciiHexDigit))
        {
            return new(NotificationError.InvalidSignature);
        }
        if (fields.Remove("vnp_SecureHashType", out var algorithm) && !algorithm.Equals("HMACSHA512", StringComparison.OrdinalIgnoreCase))
        {
            return new(NotificationError.InvalidSignature);
        }
        var canonical = Canonicalize(fields);
        var computed = HMACSHA512.HashData(signingKey, Encoding.UTF8.GetBytes(canonical));
        if (!CryptographicOperations.FixedTimeEquals(computed, Convert.FromHexString(hash)))
        {
            return new(NotificationError.InvalidSignature);
        }
        foreach (var field in new[] { "vnp_TmnCode", "vnp_TxnRef", "vnp_Amount", "vnp_TransactionNo", "vnp_ResponseCode", "vnp_TransactionStatus", "vnp_BankCode", "vnp_OrderInfo" })
        {
            if (!fields.TryGetValue(field, out var value) || string.IsNullOrEmpty(value))
            {
                return new(NotificationError.InvalidPayload);
            }
        }
        if (!IsAlphaNumeric(fields["vnp_TxnRef"], 1, 100))
        {
            return new(NotificationError.InvalidPayload);
        }
        if (!IsDigits(fields["vnp_TransactionNo"], 1, 15) || !IsDigits(fields["vnp_ResponseCode"], 2, 2) ||
            !IsDigits(fields["vnp_TransactionStatus"], 2, 2) || !IsAlphaNumeric(fields["vnp_BankCode"], 3, 20) || fields["vnp_OrderInfo"].Length > 255)
        {
            return new(NotificationError.InvalidPayload);
        }
        if (fields.TryGetValue("vnp_PayDate", out var payDate) &&
            (!IsDigits(payDate, 14, 14) || !DateTime.TryParseExact(payDate, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)))
        {
            return new(NotificationError.InvalidPayload);
        }
        if (!string.Equals(fields["vnp_TmnCode"], MerchantCode, StringComparison.Ordinal))
        {
            return new(NotificationError.WrongMerchant);
        }
        var rawAmount = fields["vnp_Amount"];
        if (!IsDigits(rawAmount, 1, 12) || !long.TryParse(rawAmount, NumberStyles.None, CultureInfo.InvariantCulture, out var amount))
        {
            return new(NotificationError.InvalidPayload);
        }
        if (fields["vnp_ResponseCode"] == "00" && fields["vnp_TransactionStatus"] == "00" && long.Parse(fields["vnp_TransactionNo"], CultureInfo.InvariantCulture) == 0)
        {
            return new(NotificationError.InvalidPayload);
        }
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
        DateTimeOffset? paidAtUtc = null;
        if (fields.TryGetValue("vnp_PayDate", out var paidAt))
        {
            paidAtUtc = new DateTimeOffset(DateTime.ParseExact(paidAt, "yyyyMMddHHmmss", CultureInfo.InvariantCulture), TimeSpan.FromHours(7)).ToUniversalTime();
        }
        return new(NotificationError.None, new(fields["vnp_TxnRef"], fields["vnp_TransactionNo"], fields["vnp_ResponseCode"], fields["vnp_TransactionStatus"], fingerprint, amount, paidAtUtc));
    }

    public NotificationResult Verify(string rawQuery, PaymentIntent expected)
    {
        var result = VerifyNotification(rawQuery);
        if (result.Error != NotificationError.None || result.Notification == null)
        {
            return result;
        }
        if (!string.Equals(result.Notification.TransactionReference, expected.TransactionReference, StringComparison.Ordinal))
        {
            return new(NotificationError.WrongReference);
        }
        if (expected.AmountVnd <= 0 || expected.AmountVnd > 9_999_999_999L || result.Notification.AmountMinor != expected.AmountVnd * 100)
        {
            return new(NotificationError.WrongAmount);
        }
        return result;
    }

    internal string SignFixture(IReadOnlyDictionary<string, string> fields)
    {
        var canonical = Canonicalize(fields);
        var hash = HMACSHA512.HashData(signingKey, Encoding.UTF8.GetBytes(canonical));
        return canonical + "&vnp_SecureHash=" + Convert.ToHexString(hash).ToLowerInvariant();
    }

    internal static string Canonicalize(IReadOnlyDictionary<string, string> fields)
    {
        return string.Join("&", fields.Where(field => !string.IsNullOrEmpty(field.Value) && field.Key != "vnp_SecureHash" && field.Key != "vnp_SecureHashType")
            .OrderBy(field => field.Key, StringComparer.Ordinal)
            .Select(field => WebUtility.UrlEncode(field.Key) + "=" + WebUtility.UrlEncode(field.Value)));
    }

    internal static Dictionary<string, string> ParseQuery(string rawQuery)
    {
        if (string.IsNullOrEmpty(rawQuery) || rawQuery.Length > 16_384)
        {
            throw new FormatException("Invalid query length.");
        }
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in rawQuery.TrimStart('?').Split('&'))
        {
            var separator = pair.IndexOf('=');
            if (separator < 1 || fields.Count >= 64)
            {
                throw new FormatException("Invalid query field.");
            }
            var name = Decode(pair[..separator]);
            var value = Decode(pair[(separator + 1)..]);
            if (!name.StartsWith("vnp_", StringComparison.Ordinal) || !name.All(character => char.IsAsciiLetterOrDigit(character) || character == '_') || !names.Add(name))
            {
                throw new FormatException("Ambiguous query field.");
            }
            fields.Add(name, value);
        }
        return fields;
    }

    private static string Decode(string value)
    {
        var bytes = new List<byte>(value.Length);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (character == '%')
            {
                if (index + 2 >= value.Length || !byte.TryParse(value.AsSpan(index + 1, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var decoded))
                {
                    throw new FormatException("Invalid percent encoding.");
                }
                bytes.Add(decoded);
                index += 2;
            }
            else if (character > 127 || char.IsControl(character))
            {
                throw new FormatException("Query must be ASCII encoded.");
            }
            else
            {
                bytes.Add(character == '+' ? (byte)' ' : (byte)character);
            }
        }
        try
        {
            var decoded = StrictUtf8.GetString(bytes.ToArray());
            if (decoded.Any(char.IsControl))
            {
                throw new FormatException("Control character in query.");
            }
            return decoded;
        }
        catch (DecoderFallbackException)
        {
            throw new FormatException("Invalid UTF-8.");
        }
    }

    private static bool IsAlphaNumeric(string value, int minimum, int maximum)
    {
        return value.Length >= minimum && value.Length <= maximum && value.All(char.IsAsciiLetterOrDigit);
    }

    private static bool IsDigits(string value, int minimum, int maximum)
    {
        return value.Length >= minimum && value.Length <= maximum && value.All(char.IsAsciiDigit);
    }
}
