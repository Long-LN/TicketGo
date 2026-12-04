namespace DataAccess.Ticket.DTO;

public sealed class LocalCustomerCredential
{
    public int UserId { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public int UserStatus { get; set; }
    public bool IsDeleted { get; set; }
}

public class LocalCustomerSessionRow
{
    public int UserId { get; set; }
    public string Fullname { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int MaxTicketPerOrder { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
}

public sealed class LocalCustomerProfileRow : LocalCustomerSessionRow
{
    public DateTime? DoB { get; set; }
    public byte? Gender { get; set; }
}

public sealed class LocalCustomerProfileWrite
{
    public int UserId { get; set; }
    public string SessionId { get; set; } = "";
    public string Fullname { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public DateTime? DoB { get; set; }
    public byte? Gender { get; set; }
}
