using APIs.HomePage.Helpers;
using DataAccess.Ticket.DTO;
using Service.HomePage.Service;
using System.Net;
using System.Text.Json.Nodes;
using Xunit;

namespace WebSecurityChecks;

public sealed class LocalSepayTests
{
    private static readonly LocalSepayAccount Account = new("ba_fixture", "va_fixture", "VQRQFIXTURE01");
    private static readonly DateTimeOffset Cutoff = DateTimeOffset.Parse("2026-11-20T03:05:00Z");
    private const string TransferCode = "SM0123456789ABCDEF";

    [Fact]
    public void MbQrEncodesExactPayeeAmountReferenceAndCrc()
    {
        const string expected = "00020101021238570010A000000727012700069704220113VQRQFIXTURE010208QRIBFTTA530370454061080005802VN62220818SM0123456789ABCDEF63041C87";
        Assert.Equal(expected, LocalVietQrPayload.CreateMbTransfer(Account.Payee, 108000, TransferCode));
        Assert.Throws<ArgumentException>(() => LocalVietQrPayload.CreateMbTransfer("ABC/123", 108000, TransferCode));
        Assert.Throws<ArgumentException>(() => LocalVietQrPayload.CreateMbTransfer(Account.Payee, 0, TransferCode));
    }

    [Fact]
    public async Task ReadTargetsFixedEndpointAndMapsOnlyExactOrderCode()
    {
        using var client = new LocalSepayReadClient(new HttpClient(new StoredResponse(Entry(), request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("https", request.RequestUri!.Scheme);
            Assert.Equal("userapi.sepay.vn", request.RequestUri.Host);
            Assert.Equal("/v2/transactions", request.RequestUri.AbsolutePath);
            Assert.Contains("bank_account_id=ba_fixture&va_id=va_fixture&transfer_type=in", request.RequestUri.Query);
            Assert.Contains("since_id=previous", request.RequestUri.Query);
            Assert.Contains("timestamp_format=iso8601", request.RequestUri.Query);
            Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
        })), "synthetic-credential");
        var page = await client.ReadAsync(Account, "previous", Cutoff.AddMinutes(-10), Cutoff, 2, default);
        Assert.False(page.HasMore);
        var entry = Assert.Single(page.Credits);
        Assert.Equal(TransferCode, entry.TransferCode);
        Assert.Equal(108000, entry.AmountVnd);
        Assert.Equal(Cutoff.AddMinutes(-1), entry.PaidAt);
    }

    [Theory]
    [InlineData("bank_account_id", "ba_other")]
    [InlineData("va_id", "va_other")]
    [InlineData("va", "VQRQOTHER01")]
    [InlineData("transfer_type", "out")]
    [InlineData("transaction_date", "2026-11-20 10:04:00")]
    public async Task OutOfScopeOrIncompleteResponseFailsClosed(string field, string value)
    {
        var entry = Entry();
        entry[field] = value;
        using var reader = new LocalSepayReadClient(new HttpClient(new StoredResponse(entry)), "synthetic-credential");
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            reader.ReadAsync(Account, null, Cutoff.AddMinutes(-10), Cutoff, 1, default));
    }

    [Theory]
    [InlineData("XSM0123456789ABCDEF")]
    [InlineData("SM0123456789ABCDEF SM1123456789ABCDEF")]
    [InlineData("A different transfer")]
    public async Task UnmatchedTransferContentCannotSelectAnOrder(string content)
    {
        var entry = Entry();
        entry["transaction_content"] = content;
        using var reader = new LocalSepayReadClient(new HttpClient(new StoredResponse(entry)), "synthetic-credential");
        var page = await reader.ReadAsync(Account, null, Cutoff.AddMinutes(-10), Cutoff, 1, default);
        Assert.Null(Assert.Single(page.Credits).TransferCode);
    }

    private static JsonObject Entry() => new()
    {
        ["id"] = "tx_fixture",
        ["bank_account_id"] = Account.AccountId,
        ["va_id"] = Account.VirtualAccountId,
        ["va"] = Account.Payee,
        ["transfer_type"] = "in",
        ["amount_in"] = 108000,
        ["amount_out"] = 0,
        ["transaction_content"] = "Thanh toan " + TransferCode,
        ["transaction_date"] = "2026-11-20T10:04:00+07:00",
        ["code"] = TransferCode
    };

    private sealed class StoredResponse(JsonObject entry, Action<HttpRequestMessage>? inspect = null) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            inspect?.Invoke(request);
            var json = "{\"status\":\"success\",\"meta\":{\"pagination\":{\"has_more\":false}},\"data\":[" + entry.ToJsonString() + "]}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            });
        }
    }
}
