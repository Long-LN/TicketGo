using Lib.Utils.Payments;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace VnpayOfflineChecks;

internal static class OfflineChecks
{
    private static readonly byte[] FixtureKey = Enumerable.Range(0, 32).Select(value => (byte)value).ToArray();
    private static readonly VnpayProtocol Protocol = new(FixtureKey);
    private static readonly DateTimeOffset CreatedAt = new(2026, 11, 10, 16, 58, 59, TimeSpan.Zero);
    private static readonly PaymentIntent Intent = new("OFFLINE20261110001", 125_000, CreatedAt, CreatedAt.AddMinutes(10));
    private static readonly List<object> Results = [];
    private static int failures;

    public static int Main(string[] args)
    {
        if (args.Length != 0 && (args.Length != 2 || args[0] != "--report"))
        {
            Console.Error.WriteLine("Usage: VnpayOfflineChecks [--report path]");
            return 2;
        }
        using var vectors = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "offline-vectors.json")));
        var requestVector = vectors.RootElement.GetProperty("request");
        var notificationVector = vectors.RootElement.GetProperty("notification");
        var valid = notificationVector.GetProperty("query").GetString()!;
        Run("request_matches_independent_python_vector", () => Equal(requestVector.GetProperty("query").GetString(), Protocol.CreatePaymentQuery(Intent)));
        Run("notification_matches_independent_python_vector", () => Success(Protocol.Verify(valid, Intent)));
        Run("form_encoding_matches_independent_python_vector", () =>
        {
            var encoding = vectors.RootElement.GetProperty("encoding");
            var fields = encoding.GetProperty("fields").EnumerateObject().ToDictionary(field => field.Name, field => field.Value.GetString()!);
            Equal(encoding.GetProperty("query").GetString(), Protocol.SignFixture(fields));
        });
        Run("hmac_sha512_matches_rfc4231_case1", () =>
        {
            var hash = HMACSHA512.HashData(Enumerable.Repeat((byte)0x0b, 20).ToArray(), Encoding.ASCII.GetBytes("Hi There"));
            Equal("87aa7cdea5ef619d4ff0b4241a1d6cb02379f4e2ce4ec2787ad0b30545e17cde" +
                "daa833b7d6b8a702038b274eaea3f4e4be9d914eeb61f1702e696c203a126854", Convert.ToHexString(hash).ToLowerInvariant());
        });
        Run("request_amount_times_100_and_vietnam_midnight", () =>
        {
            var fields = VnpayProtocol.ParseQuery(Protocol.CreatePaymentQuery(Intent));
            Equal("12500000", fields["vnp_Amount"]);
            Equal("20261110235859", fields["vnp_CreateDate"]);
            Equal("20261111000859", fields["vnp_ExpireDate"]);
            Equal(false, fields.ContainsKey("vnp_SecureHashType"));
            Equal(true, new Uri(fields["vnp_ReturnUrl"]).IsLoopback);
        });
        Run("request_optional_domestic_bank", () => Equal("VNBANK", VnpayProtocol.ParseQuery(Protocol.CreatePaymentQuery(Intent, "VNBANK"))["vnp_BankCode"]));
        Run("request_deadline_truncates_without_extension", () =>
        {
            var fields = VnpayProtocol.ParseQuery(Protocol.CreatePaymentQuery(Intent with { ExpiresAt = Intent.ExpiresAt.AddMilliseconds(999) }));
            Equal("20261111000859", fields["vnp_ExpireDate"]);
        });
        Run("request_maximum_12_digit_amount", () => Equal("999999999900", VnpayProtocol.ParseQuery(Protocol.CreatePaymentQuery(Intent with { AmountVnd = 9_999_999_999L }))["vnp_Amount"]));
        foreach (var amount in new[] { 0L, -1L, 10_000_000_000L, long.MaxValue })
        {
            Run("reject_request_amount_" + amount.ToString(CultureInfo.InvariantCulture), () => Throws<ArgumentOutOfRangeException>(() => Protocol.CreatePaymentQuery(Intent with { AmountVnd = amount })));
        }
        Run("reject_expired_request_deadline", () => Throws<ArgumentException>(() => Protocol.CreatePaymentQuery(Intent with { ExpiresAt = CreatedAt })));
        Run("reject_subsecond_request_window", () => Throws<ArgumentException>(() => Protocol.CreatePaymentQuery(Intent with { ExpiresAt = CreatedAt.AddMilliseconds(900) })));
        Run("reject_unescaped_reference", () => Throws<ArgumentException>(() => Protocol.CreatePaymentQuery(Intent with { TransactionReference = "order&amount=1" })));
        Run("reject_invalid_bank_code", () => Throws<ArgumentException>(() => Protocol.CreatePaymentQuery(Intent, "NCB&x=1")));
        Run("reject_empty_fixture_key", () => Throws<ArgumentException>(() => new VnpayProtocol([])));
        Run("ordinal_sort_and_form_encoding", () => Equal("vnp_A=a%2Bb+%26c%3D%2F%25&vnp_B=two", VnpayProtocol.Canonicalize(new Dictionary<string, string> { ["vnp_B"] = "two", ["vnp_A"] = "a+b &c=/%" })));
        Run("current_culture_does_not_change_signature", () =>
        {
            var old = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
                Equal(requestVector.GetProperty("query").GetString(), Protocol.CreatePaymentQuery(Intent));
                Success(Protocol.Verify(valid, Intent));
            }
            finally
            {
                CultureInfo.CurrentCulture = old;
            }
        });
        Run("query_order_does_not_change_verification", () => Success(Protocol.Verify(string.Join("&", valid.Split('&').Reverse()), Intent)));
        Run("percent20_and_plus_are_equivalent", () => Success(Protocol.Verify(valid.Replace("+", "%20", StringComparison.Ordinal), Intent)));
        Run("leading_question_mark_is_supported", () => Success(Protocol.Verify("?" + valid, Intent)));
        Run("uppercase_signature_is_supported", () =>
        {
            var fields = VnpayProtocol.ParseQuery(valid);
            Success(Protocol.Verify(valid.Replace(fields["vnp_SecureHash"], fields["vnp_SecureHash"].ToUpperInvariant(), StringComparison.Ordinal), Intent));
        });
        Run("sha512_hash_type_is_supported", () => Success(Protocol.Verify(valid + "&vnp_SecureHashType=HMACSHA512", Intent)));
        Run("reject_legacy_hash_downgrade", () => Error(NotificationError.InvalidSignature, valid + "&vnp_SecureHashType=SHA256"));
        Run("reject_wrong_key", () => Equal(NotificationError.InvalidSignature, new VnpayProtocol(Enumerable.Repeat((byte)99, 32).ToArray()).Verify(valid, Intent).Error));
        Run("reject_modified_amount_before_business_checks", () => Error(NotificationError.InvalidSignature, valid.Replace("12500000", "12500100", StringComparison.Ordinal)));
        Run("reject_modified_status", () => Error(NotificationError.InvalidSignature, valid.Replace("vnp_ResponseCode=00", "vnp_ResponseCode=24", StringComparison.Ordinal)));
        Run("reject_added_unsigned_vnp_field", () => Error(NotificationError.InvalidSignature, valid + "&vnp_Extra=value"));
        Run("reject_missing_signature", () => Error(NotificationError.InvalidSignature, valid[..valid.IndexOf("&vnp_SecureHash=", StringComparison.Ordinal)]));
        Run("reject_nonhex_signature", () => Error(NotificationError.InvalidSignature, "vnp_SecureHash=" + new string('z', 128)));
        Run("reject_short_signature", () => Error(NotificationError.InvalidSignature, "vnp_SecureHash=ab"));
        foreach (var suffix in new[] { "&vnp_Amount=12500000", "&vnp_%41mount=12500000", "&vnp_amount=12500000", "&vnp_SecureHash=ab", "&vnp_Extra=%", "&vnp_Extra=%GG", "&vnp_Extra=%C0%AF", "&vnp_Extra=%00", "&untrusted=1", "&broken", "&" })
        {
            var index = Results.Count;
            Run("reject_ambiguous_or_malformed_query_" + index, () => Error(NotificationError.InvalidPayload, valid + suffix));
        }
        Run("reject_oversize_query", () => Error(NotificationError.InvalidPayload, "vnp_Extra=" + new string('a', 16_384)));
        Run("reject_more_than_64_fields", () => Error(NotificationError.InvalidPayload, string.Join("&", Enumerable.Range(0, 65).Select(index => "vnp_A" + index + "=1"))));
        Run("reject_signed_wrong_merchant", () => Error(NotificationError.WrongMerchant, Changed(valid, "vnp_TmnCode", "OTHER001")));
        Run("reject_signed_wrong_reference", () => Error(NotificationError.WrongReference, Changed(valid, "vnp_TxnRef", "OTHERORDER")));
        Run("reject_signed_malformed_reference_before_DAO", () => Error(NotificationError.InvalidPayload, Changed(valid, "vnp_TxnRef", "../other")));
        Run("reject_signed_oversize_reference_before_DAO", () => Error(NotificationError.InvalidPayload, Changed(valid, "vnp_TxnRef", new string('a', 101))));
        Run("reject_signed_wrong_amount", () => Error(NotificationError.WrongAmount, Changed(valid, "vnp_Amount", "12500001")));
        Run("reject_signed_unscaled_amount", () => Error(NotificationError.WrongAmount, Changed(valid, "vnp_Amount", "125000")));
        foreach (var value in new[] { "-1", "+12500000", "125000.00", "12500000 ", "1000000000000", "１２５０００００" })
        {
            var index = Results.Count;
            Run("reject_signed_malformed_amount_" + index, () => Error(NotificationError.InvalidPayload, Changed(valid, "vnp_Amount", value)));
        }
        foreach (var field in new[] { "vnp_TmnCode", "vnp_TxnRef", "vnp_Amount", "vnp_TransactionNo", "vnp_ResponseCode", "vnp_TransactionStatus", "vnp_BankCode", "vnp_OrderInfo" })
        {
            Run("reject_signed_missing_" + field, () => Error(NotificationError.InvalidPayload, Changed(valid, field, null)));
        }
        Run("reject_invalid_pay_date", () => Error(NotificationError.InvalidPayload, Changed(valid, "vnp_PayDate", "20260230010101")));
        Run("reject_invalid_transaction_number", () => Error(NotificationError.InvalidPayload, Changed(valid, "vnp_TransactionNo", "notnumeric")));
        foreach (var codes in new[] { ("00", "00"), ("00", "01"), ("00", "02"), ("00", "04"), ("00", "07"), ("07", "00"), ("24", "00"), ("51", "02"), ("99", "99") })
        {
            Run("success_requires_both_codes_" + codes.Item1 + "_" + codes.Item2, () =>
            {
                var query = Changed(Changed(valid, "vnp_ResponseCode", codes.Item1), "vnp_TransactionStatus", codes.Item2);
                var result = Protocol.Verify(query, Intent);
                Equal(NotificationError.None, result.Error);
                Equal(codes == ("00", "00"), result.Notification?.IsSuccess);
            });
        }
        Run("return_is_display_only_and_does_not_acknowledge_payment", () =>
        {
            var fixture = new OfflineReceiptFixture(Protocol, Intent);
            Success(fixture.Return(valid));
            Equal(("PENDING_OFFLINE", 0), fixture.Snapshot());
        });
        Run("offline_ipn_accepts_once_and_retry_is_idempotent", () =>
        {
            var fixture = new OfflineReceiptFixture(Protocol, Intent);
            Equal("00", fixture.Ipn(valid, CreatedAt.AddMinutes(3)));
            Equal("02", fixture.Ipn(valid, CreatedAt.AddMinutes(30)));
            Equal(("VERIFIED_OFFLINE", 1), fixture.Snapshot());
        });
        Run("offline_reordered_retry_is_same_receipt", () =>
        {
            var fixture = new OfflineReceiptFixture(Protocol, Intent);
            Equal("00", fixture.Ipn(valid, CreatedAt.AddMinutes(3)));
            Equal("02", fixture.Ipn(string.Join("&", valid.Split('&').Reverse()), CreatedAt.AddMinutes(4)));
        });
        Run("offline_parallel_ipn_accepts_one_receipt", () =>
        {
            var fixture = new OfflineReceiptFixture(Protocol, Intent);
            var responses = new string[32];
            Parallel.For(0, responses.Length, index => responses[index] = fixture.Ipn(valid, CreatedAt.AddMinutes(3)));
            Equal(1, responses.Count(value => value == "00"));
            Equal(31, responses.Count(value => value == "02"));
            Equal(("VERIFIED_OFFLINE", 1), fixture.Snapshot());
        });
        Run("offline_conflicting_retry_is_reviewed", () =>
        {
            var fixture = new OfflineReceiptFixture(Protocol, Intent);
            Equal("00", fixture.Ipn(valid, CreatedAt.AddMinutes(3)));
            Equal("99", fixture.Ipn(Changed(valid, "vnp_TransactionNo", "1000002"), CreatedAt.AddMinutes(4)));
            Equal(("REVIEW_OFFLINE", 1), fixture.Snapshot());
        });
        foreach (var delay in new[] { TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(11) })
        {
            Run("offline_late_success_is_reviewed_at_" + delay.TotalMinutes + "_minutes", () =>
            {
                var fixture = new OfflineReceiptFixture(Protocol, Intent);
                Equal("00", fixture.Ipn(valid, CreatedAt + delay));
                Equal(("REVIEW_OFFLINE", 1), fixture.Snapshot());
            });
        }
        Run("offline_canceled_attempt_cannot_be_reopened_by_success", () =>
        {
            var fixture = new OfflineReceiptFixture(Protocol, Intent);
            fixture.Cancel();
            Equal("00", fixture.Ipn(valid, CreatedAt.AddMinutes(3)));
            Equal(("REVIEW_OFFLINE", 1), fixture.Snapshot());
        });
        Run("offline_failure_is_recorded_without_success", () =>
        {
            var fixture = new OfflineReceiptFixture(Protocol, Intent);
            var failed = Changed(Changed(valid, "vnp_ResponseCode", "24"), "vnp_TransactionStatus", "02");
            Equal("00", fixture.Ipn(failed, CreatedAt.AddMinutes(3)));
            Equal(("NOT_SUCCESSFUL_OFFLINE", 1), fixture.Snapshot());
        });
        Run("offline_invalid_notifications_never_record_receipts", () =>
        {
            var fixture = new OfflineReceiptFixture(Protocol, Intent);
            Equal("97", fixture.Ipn(valid + "&vnp_Extra=1", CreatedAt));
            Equal("04", fixture.Ipn(Changed(valid, "vnp_Amount", "1"), CreatedAt));
            Equal("01", fixture.Ipn(Changed(valid, "vnp_TxnRef", "UNKNOWN"), CreatedAt));
            Equal(("PENDING_OFFLINE", 0), fixture.Snapshot());
        });
        var report = new
        {
            scope = "VNPAY_OFFLINE_PROTOCOL_AND_IN_MEMORY_POLICY_ONLY",
            completed_at = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)),
            result = failures == 0 ? "PASS" : "FAIL",
            passed = Results.Count - failures,
            failed = failures,
            database_access = false,
            network_access = false,
            ticket_issuance = false,
            checks = Results
        };
        if (args.Length == 2)
        {
            File.WriteAllText(args[1], JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
        }
        Console.WriteLine($"{report.result}: {report.passed}/{Results.Count} offline checks; network=0, DB=0, tickets=0.");
        return failures == 0 ? 0 : 1;
    }

    private static string Changed(string query, string field, string? value)
    {
        var fields = VnpayProtocol.ParseQuery(query);
        fields.Remove("vnp_SecureHash");
        if (value == null)
        {
            fields.Remove(field);
        }
        else
        {
            fields[field] = value;
        }
        return Protocol.SignFixture(fields);
    }

    private static void Error(NotificationError expected, string query)
    {
        var result = Protocol.Verify(query, Intent);
        Equal(expected, result.Error);
        Equal<VerifiedNotification?>(null, result.Notification);
    }

    private static void Success(NotificationResult result)
    {
        Equal(NotificationError.None, result.Error);
        Equal(true, result.Notification?.IsSuccess);
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException("Assertion failed; fixture payload omitted.");
        }
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return;
        }
        throw new InvalidOperationException("Expected validation failure.");
    }

    private static void Run(string name, Action check)
    {
        try
        {
            check();
            Results.Add(new { name, result = "PASS" });
        }
        catch (Exception exception)
        {
            failures++;
            Results.Add(new { name, result = "FAIL", error_type = exception.GetType().Name });
            Console.Error.WriteLine("FAIL: " + name + " (" + exception.GetType().Name + ")");
        }
    }
}
