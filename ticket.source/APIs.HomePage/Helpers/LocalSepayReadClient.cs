using DataAccess.Ticket.DTO;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace APIs.HomePage.Helpers;

public sealed partial class LocalSepayReadClient(HttpClient client, string token) : IDisposable
{
    private const string TransactionsUrl = "https://userapi.sepay.vn/v2/transactions";

    public async Task<SepayPage> ReadAsync(LocalSepayAccount account, string? sinceId,
        DateTimeOffset from, DateTimeOffset until, int page, CancellationToken cancellationToken)
    {
        var query = $"bank_account_id={Uri.EscapeDataString(account.AccountId)}&va_id={Uri.EscapeDataString(account.VirtualAccountId)}"
            + "&transfer_type=in&transaction_date_sort=asc&timestamp_format=iso8601&per_page=100"
            + "&transaction_date_to=" + Uri.EscapeDataString(VietnamTime(until))
            + "&page=" + page.ToString(CultureInfo.InvariantCulture);
        query += sinceId == null
            ? "&transaction_date_from=" + Uri.EscapeDataString(VietnamTime(from))
            : "&since_id=" + Uri.EscapeDataString(sinceId);
        using var request = new HttpRequestMessage(HttpMethod.Get, TransactionsUrl + "?" + query);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var data = await response.Content.ReadFromJsonAsync<SepayResponse>(cancellationToken);
        if (data?.Status != "success" || data.Transactions == null || data.Transactions.Length > 100 ||
            data.Meta?.Pagination?.HasMore is not bool hasMore || (hasMore && data.Transactions.Length == 0))
            throw new InvalidDataException("Invalid SePay page.");

        var entries = new List<SepayCredit>(data.Transactions.Length);
        foreach (var entry in data.Transactions)
        {
            if (entry == null || !IsIdentifier(entry.Id) || entry.AccountId != account.AccountId ||
                entry.VaId != account.VirtualAccountId || entry.Va != account.Payee || entry.Direction != "in" ||
                entry.AmountIn is not > 0 || entry.AmountOut != 0 || entry.Timestamp == null ||
                !TimestampWithOffset().IsMatch(entry.Timestamp) ||
                !DateTimeOffset.TryParse(entry.Timestamp, CultureInfo.InvariantCulture, DateTimeStyles.None, out var paidAt))
                throw new InvalidDataException("SePay transaction did not match the configured VA or schema.");

            var code = ExactTransferCode(entry.Content, entry.Code);
            entries.Add(new SepayCredit(entry.Id!, code, entry.AmountIn.Value, paidAt));
        }
        return new SepayPage(entries, hasMore);
    }

    public static bool IsIdentifier(string? value) => value != null && IdPattern().IsMatch(value);

    public void Dispose() => client.Dispose();

    private static string VietnamTime(DateTimeOffset utc) =>
        utc.ToOffset(TimeSpan.FromHours(7)).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private static string? ExactTransferCode(string? text, string? providerCode)
    {
        if (text is not { Length: > 0 and <= 4096 })
            return null;
        var codes = CodePattern().Matches(text).Select(match => match.Value.ToUpperInvariant()).Distinct().ToArray();
        return codes.Length == 1 && (string.IsNullOrEmpty(providerCode) || string.Equals(providerCode, codes[0], StringComparison.OrdinalIgnoreCase))
            ? codes[0]
            : null;
    }

    [GeneratedRegex(@"\A[A-Za-z0-9_-]{1,100}\z", RegexOptions.CultureInvariant)]
    private static partial Regex IdPattern();

    [GeneratedRegex(@"(?<![A-Za-z0-9])[sS][mM][A-Fa-f0-9]{16}(?![A-Za-z0-9])", RegexOptions.CultureInvariant)]
    private static partial Regex CodePattern();

    [GeneratedRegex(@"\A\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|[+-]\d{2}:\d{2})\z", RegexOptions.CultureInvariant)]
    private static partial Regex TimestampWithOffset();

    private sealed record SepayResponse(
        [property: JsonPropertyName("status")] string? Status,
        [property: JsonPropertyName("data")] Transaction?[]? Transactions,
        [property: JsonPropertyName("meta")] PageMeta? Meta);

    private sealed record PageMeta([property: JsonPropertyName("pagination")] Pagination? Pagination);
    private sealed record Pagination([property: JsonPropertyName("has_more")] bool? HasMore);
    private sealed record Transaction(
        [property: JsonPropertyName("id")] string? Id,
        [property: JsonPropertyName("bank_account_id")] string? AccountId,
        [property: JsonPropertyName("va_id")] string? VaId,
        [property: JsonPropertyName("va")] string? Va,
        [property: JsonPropertyName("transfer_type")] string? Direction,
        [property: JsonPropertyName("amount_in")] long? AmountIn,
        [property: JsonPropertyName("amount_out")] long? AmountOut,
        [property: JsonPropertyName("transaction_content")] string? Content,
        [property: JsonPropertyName("code")] string? Code,
        [property: JsonPropertyName("transaction_date")] string? Timestamp);
}

public sealed record SepayCredit(string Id, string? TransferCode, long AmountVnd, DateTimeOffset PaidAt);
public sealed record SepayPage(IReadOnlyList<SepayCredit> Credits, bool HasMore);
