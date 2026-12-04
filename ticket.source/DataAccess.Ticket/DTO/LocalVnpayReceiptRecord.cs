namespace DataAccess.Ticket.DTO;

public sealed class LocalVnpayReceiptRecord
{
    public string TxnRef { get; set; } = "";
    public string MerchantCode { get; set; } = "";
    public long AmountMinor { get; set; }
    public string TransactionNo { get; set; } = "";
    public string ResponseCode { get; set; } = "";
    public string TransactionStatus { get; set; } = "";
    public string PayloadHash { get; set; } = "";
    public DateTime? PayDateUtc { get; set; }
}
