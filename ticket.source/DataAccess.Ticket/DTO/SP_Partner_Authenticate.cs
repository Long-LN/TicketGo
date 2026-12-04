namespace DataAccess.Ticket.DTO;

public class PartnerLoginRequest
{
    /// <summary>
    /// Tên đăng nhập Đại lý
    /// </summary>
    public string Username { get; set; } = "";
    /// <summary>
    /// Hash mật khẩu (MD5/SHA)
    /// </summary>
    public string PasswordHash { get; set; } = "";
    /// <summary>
    /// Chuỗi thông tin thiết bị (UserAgent / Fingerprint)
    /// </summary>
    public string DeviceDetail { get; set; } = "";
    /// <summary>
    /// WEB / MOBILE / TABLET
    /// </summary>
    public string DeviceType { get; set; } = "";
    /// <summary>
    /// Địa chỉ IP client
    /// </summary>
    public string ClientIP { get; set; } = "";
    /// <summary>
    /// Số giờ Token có hiệu lực (mặc định 24h)
    /// </summary>
    public int TokenExpireHours { get; set; } = 24;
}
public class PartnerLoginResponse : BaseActionResponse
{
    public int PartnerID { get; set; }

    public string PartnerName { get; set; } = "";

    public string AccessToken { get; set; } = "";

    public DateTime? TokenExpiredAt { get; set; }
}

public class PartnerGetProfileRequest
{
    public int PartnerID { get; set; }
}
public class PartnerGetProfileDto
{
    public int PartnerID { get; set; }

    public string PartnerCode { get; set; } = null!;

    public string PartnerName { get; set; } = null!;

    public string? Username { get; set; }

    public string? PasswordHash { get; set; }

    public string? FullName { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public DateTime? DOB { get; set; }

    public byte? Gender { get; set; }

    public string? IDCard { get; set; }

    public string? Address { get; set; }
    public int CountryID { get; set; }
    public int ProvinceID { get; set; }
    public int WardID { get; set; }

    public string? ContractFileUrl { get; set; }

    public decimal? CommissionRate { get; set; }

    public long? TotalDebt { get; set; }

    public long? TotalPaid { get; set; }

    public long? CurrentDebt { get; set; }

    public string? Status { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
public class PartnerChangePasswordRequest
{
    public int PartnerID { get; set; }
    public string OldPasswordHash { get; set; } = "";
    public string NewPasswordHash { get; set; } = "";
}
public class PartnerChangePasswordResponse : BaseActionResponse
{
}
public class PartnerUpdateProfileDto
{
    public int PartnerID { get; set; }
    public string FullName { get; set; } = "";
    public byte Gender { get; set; }
    public DateTime? DOB { get; set; }
    public string IDCard { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public int CountryID { get; set; }
    public int ProvinceID { get; set; }
    public int WardID { get; set; }
    public string Address { get; set; } = "";
}
public class PartnerUpdateProfileResponse : BaseActionResponse
{
}
public class PartnerLogoutRequest
{
    public string AccessToken { get; set; } = "";
}
public class PartnerLogoutResponse : BaseActionResponse
{
}