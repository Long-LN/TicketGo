namespace Model.HomePage;

public sealed class LocalVietQrAttempt
{
    public Guid OrderId { get; init; }
    public string Mode { get; init; } = "";
    public string TransferCode { get; init; } = "";
    public string? Payee { get; init; }
    public string? PaymentPayload { get; set; }
    public long AmountVnd { get; init; }
    public DateTimeOffset ExpiresAtUtc { get; init; }
    public string OrderStatus { get; init; } = "";
    public string State { get; init; } = "";
    public bool CanPay { get; init; }
}
