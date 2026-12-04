namespace DataAccess.Ticket.DTO;

public class GateWebLoginRequest
{
    public int UserID { get; set; }
    public string UserName { get; set; }
    public string GateCode { get; set; }
    public string ClientIP { get; set; }
    public int TokenExpireHours { get; set; }
}

public class GateWebLoginResponse : BaseActionResponse
{
    public string AccessToken { get; set; }
}
public class GateWebValidateTokenRequest
{
    public string AccessToken { get; set; }
}

public class GateWebValidateTokenResponse : BaseActionResponse
{
    public int UserID { get; set; }
    public string UserName { get; set; }
    public string GateCode { get; set; }
}
public class GateWebLogoutResponse : BaseActionResponse
{
}
public class GateWebValidateTicketQRResponseDto : BaseActionResponse
{
    public long TicketID { get; set; }
    public long OrderID { get; set; }
    public short CheckInStatus { get; set; }
    public int TicketScheduleId { get; set; }
    public string OrderStatus { get; set; }
    public string OrderCode { get; set; }
    public string CustomerName { get; set; }
    public string CustomerPhone { get; set; }
    public string CustomerEmail { get; set; }
    public string SeatName { get; set; }
    public string SeatTypeName { get; set; }
}
public class GateWebConfirmCheckInRequestData
{
    public long TicketID { get; set; }
    public int ScheduleId { get; set; }
    public string GateCode { get; set; } = string.Empty;
    public string ScannedBy { get; set; }
}

public class GateWebConfirmCheckInResponse : BaseActionResponse
{
}
public class GateWebScheduleDto
{
    public int ScheduleId { get; set; }
    public string ShowName { get; set; }
    public string? PosterUrl { get; set; }
    public string HallName { get; set; }
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public DateTime? CheckInTime { get; set; }
    public DateTime? CheckInEndTime { get; set; }
    public string Status { get; set; }
    public int TotalTickets { get; set; }
    public int CheckedInCount { get; set; }
    public string CheckInStatusText { get; set; }
    public int SortPriority { get; set; }
}
public class GateWebCheckInHistoryDto
{
    public string OrderCode { get; set; }
    public string CustomerName { get; set; }
    public string ScannedBy { get; set; }
    public string SeatName { get; set; }
    public DateTime ScannedAt { get; set; }
}
public class GateWebScheduleStatsResponse : BaseActionResponse
{
    public int TotalTickets { get; set; }
    public int CheckedInCount { get; set; }
}

public class UserFunction
{
    public int UserID { get; set; }
    public string UserName { get; set; }
    public int FunctionID { get; set; }
    public string FunctionName { get; set; }
    public string ActionName { get; set; }
    public int FatherID { get; set; }
    public string FatherName { get; set; }
    public bool IsAllowed { get; set; }
    public bool IsGrant { get; set; }
    public bool IsInsert { get; set; }
    public bool IsUpdate { get; set; }
    public bool IsDelete { get; set; }
    public bool IsRead { get; set; }
    public bool IsAssigned { get; set; }
    public int CreatedUserID { get; set; }
}

public class Users
{
    public int UserID { get; set; }
    public string Username { get; set; }
    public string Email { get; set; }
    public string FullName { get; set; }
    public string Password { get; set; }
    public bool IsAdministrator { get; set; }
    public DateTime CreatedTime { get; set; }
    public string CreatedUser { get; set; }
    public bool Status { get; set; }
    public bool IsLock { get; set; } //0:mở , 1:đóng
}
