using Lib.Utils.Models;

namespace Model.AppCheckIn;

public class GateWebLoginRequestData : RequestData
{
    public string UserName { get; set; }
    /// <summary>
    /// Mật khẩu đã encrypt MD5
    /// </summary>
    public string Password { get; set; }
    public string ClientIP { get; set; }
    public int TokenExpireHours { get; set; } = 12; // Mặc định 12h theo SP
}
public class GateWebLogoutRequestData : RequestData
{
    public string AccessToken { get; set; }
}
public class GateWebValidateTokenRequestData: RequestData
{
    public string AccessToken { get; set; }
}
public class GateWebValidateTicketQRRequestData : RequestData
{
    public string QRCodeHash { get; set; }
    public int ScheduleId { get; set; }
}
public class GateWebGetActiveSchedulesRequestData : RequestData
{
    public string? Keyword { get; set; }
}
public class GateWebGetCheckInHistoryRequestData : RequestData
{
    public int ScheduleId { get; set; }
    public string? Keyword { get; set; }
}
public class GateWebGetScheduleStatsRequestData : RequestData
{
    public int ScheduleId { get; set; }
}
public class GetAccountInfoRequestData : RequestData
{
    public string UserName { get; set; }
}
