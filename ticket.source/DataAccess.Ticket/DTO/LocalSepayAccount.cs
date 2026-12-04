namespace DataAccess.Ticket.DTO;

public sealed record LocalSepayAccount(string AccountId, string VirtualAccountId, string Payee);

public sealed class LocalSepayCursor
{
    public string? TransactionId { get; set; }
    public string? FirstOrderUtc { get; set; }
}
