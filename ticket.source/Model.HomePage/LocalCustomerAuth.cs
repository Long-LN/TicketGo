namespace Model.HomePage;

public sealed class LocalCustomerLoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LocalCustomerProfile
{
    public int UserId { get; set; }
    public string Fullname { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int MaxTicketPerOrder { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
}

// Only the server-side web client consumes this response; never forward it to browser JavaScript.
public sealed class LocalCustomerLoginData : LocalCustomerProfile
{
    public string ShortAccessToken { get; set; } = string.Empty;
}

public sealed class LocalCustomerProfileDetails : LocalCustomerProfile
{
    public DateTime? DoB { get; set; }
    public byte? Gender { get; set; }
}

public sealed class LocalCustomerProfileUpdate
{
    public string Fullname { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public DateTime? DoB { get; set; }
    public byte? Gender { get; set; }
}

public sealed class LocalCustomerPasswordChange
{
    public string CurrentPassword { get; set; } = "";
    public string NewPassword { get; set; } = "";
    public string ConfirmPassword { get; set; } = "";
}
