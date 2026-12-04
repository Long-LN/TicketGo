namespace Model.AppCheckIn;

public sealed class LocalGateLogin
{
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
}

public sealed class LocalGateScan
{
    public int ScheduleId { get; set; }
    public string QRCode { get; set; } = "";
    public Guid RequestId { get; set; }
}
