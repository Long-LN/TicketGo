namespace DataAccess.Ticket.DTO;

public class PartnerDebtSummaryResponse : BaseActionResponse
{
    public int PartnerID { get; set; }
    public string PartnerCode { get; set; }
    public string PartnerName { get; set; }
    public decimal CommissionRate { get; set; }
    public string Status { get; set; }
    public long TotalDebt { get; set; }
    public long TotalPaid { get; set; }
    public long CurrentDebt { get; set; }
    public long DebtLimit { get; set; }
    public long RemainingLimit { get; set; }
    public int LimitID { get; set; }
}
public class PartnerGetDebtHistoryRequest
{
    public string? Keyword { get; set; }
    public int PartnerID { get; set; }
    public string? TransactionType { get; set; }
    public string ? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int PageIndex { get; set; }
    public int PageSize { get; set; }
}
public class PartnerDebtCheckoutRequest
{
    public int PartnerID { get; set; }
    public long Amount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
}
public class PartnerDebtPaymentUpdateRequest
{
    public string PaymentCode { get; set; } = string.Empty;
    public string TransCode_Gateway { get; set; } = string.Empty;
    public string GatewayStatus { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public string BankCode { get; set; } = string.Empty;
}
public class PartnerDebtHistoryResponse
{
    public long PaymentID { get; set; }
    public long RequestID { get; set; }
    public string PaymentCode { get; set; }
    public string TransCode_Gateway { get; set; }
    public string GatewayStatus { get; set; }
    public string TransactionType { get; set; }
    public long Amount { get; set; }
    public long FeeAmount { get; set; }
    public string PaymentMethod { get; set; }
    public DateTime PaymentTime { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public long? OrderID { get; set; }
    public string Reason { get; set; }
    public string ReceiptUrl { get; set; }
    public string Status { get; set; }
    public string RecordedBy { get; set; }
}
public class PartnerDebtCheckoutResponse : BaseActionResponse
{
    public string PaymentCode { get; set; }
}
