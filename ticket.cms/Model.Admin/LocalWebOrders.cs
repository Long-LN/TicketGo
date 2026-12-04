namespace Model.Admin;

public sealed class LocalWebCancellationDecision
{
    public Guid OrderId { get; set; }
    public Guid RequestId { get; set; }
    public string State { get; set; } = "";
    public string? Note { get; set; }
    public string? Reference { get; set; }
}

public sealed class LocalWebOrderConfirmRequest
{
    public Guid OrderId { get; set; }
    public Guid RequestId { get; set; }
    public long Revision { get; set; }
    public long Amount { get; set; }
    public string Reference { get; set; } = "";
    public string Reason { get; set; } = "";
}

public sealed class LocalWebGateGrantRequest
{
    public int StaffId { get; set; }
    public int ScheduleId { get; set; }
    public bool Active { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public Guid RequestId { get; set; }
    public string Reason { get; set; } = "";
}

public sealed class LocalWebTicketRevokeRequest
{
    public Guid TicketId { get; set; }
    public Guid RequestId { get; set; }
    public string Reason { get; set; } = "";
}
