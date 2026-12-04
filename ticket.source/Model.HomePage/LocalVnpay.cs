using System.Text.Json.Serialization;

namespace Model.HomePage;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class LocalVnpayPrepareRequest
{
    public Guid RequestId { get; set; }
    public long Revision { get; set; }
}

public sealed class LocalVnpayAttempt
{
    public Guid AttemptId { get; set; }
    public Guid OrderId { get; set; }
    public string Mode { get; set; } = "";
    public bool AutoIssueEnabled { get; set; }
    public string ConfirmationSource { get; set; } = "";
    public string TxnRef { get; set; } = "";
    public long AmountVnd { get; set; }
    public long OrderRevision { get; set; }
    public string State { get; set; } = "";
    public string OrderStatus { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset ServerUtc { get; set; }
    public bool IsExpired { get; set; }
    public bool CanPrepare { get; set; }
    public string? GatewayTransactionNo { get; set; }
    public string? SignedQuery { get; set; }
    public int ReceiptCount { get; set; }
    public List<LocalVnpayReceipt> Receipts { get; set; } = [];
}

public sealed class LocalVnpayReceipt
{
    public long ReceiptId { get; set; }
    public string TransactionNo { get; set; } = "";
    public string ResponseCode { get; set; } = "";
    public string TransactionStatus { get; set; } = "";
    public string Disposition { get; set; } = "";
    public DateTimeOffset? PayDateUtc { get; set; }
    public DateTimeOffset ReceivedAtUtc { get; set; }
}

public sealed record LocalVnpayAck(string RspCode, string Message);
