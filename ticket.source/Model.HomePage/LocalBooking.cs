namespace Model.HomePage;

public sealed class LocalBookingSchedule
{
    public int ScheduleId { get; set; }
    public int ShowId { get; set; }
    public string ShowName { get; set; } = "";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; } = "";
}

public sealed class LocalBookingSelectionRequest
{
    public int ScheduleId { get; set; }
    public int[]? SeatIds { get; set; }
    public Guid RequestId { get; set; }
    public long ExpectedRevision { get; set; }
}

public sealed class LocalBookingReleaseRequest
{
    public Guid HoldId { get; set; }
    public Guid RequestId { get; set; }
    public long ExpectedRevision { get; set; }
}

public sealed class LocalBookingSnapshot
{
    public int ScheduleId { get; set; }
    public DateTimeOffset ServerUtc { get; set; }
    public long Revision { get; set; }
    public int MaxTicketPerOrder { get; set; }
    public bool CanHold { get; set; }
    public Guid? HoldId { get; set; }
    public Guid? PendingOrderId { get; set; }
    public DateTimeOffset? ExpiresAtUtc { get; set; }
    public decimal TotalAmount { get; set; }
    public List<LocalBookingSeat> Seats { get; set; } = [];
}

public sealed class LocalBookingSeat
{
    public int SeatId { get; set; }
    public string SeatName { get; set; } = "";
    public string SeatType { get; set; } = "";
    public string Color { get; set; } = "";
    public string RowName { get; set; } = "";
    public int SeatNumber { get; set; }
    public int? GridRow { get; set; }
    public int? GridColumn { get; set; }
    public decimal? X { get; set; }
    public decimal? Y { get; set; }
    public decimal? Width { get; set; }
    public decimal? Height { get; set; }
    public decimal Price { get; set; }
    public string Status { get; set; } = "";
    public bool IsMine { get; set; }
}
