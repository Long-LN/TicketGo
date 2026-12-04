namespace Model.HomePage;

public sealed class LocalOrderRequest
{
    public Guid HoldId { get; set; }
    public Guid OrderId { get; set; }
    public Guid RequestId { get; set; }
    public long Revision { get; set; }
    public string? VoucherCode { get; set; }
    public string? Reason { get; set; }
}

public sealed class LocalOrder
{
    public Guid OrderId { get; set; }
    public Guid HoldId { get; set; }
    public int ScheduleId { get; set; }
    public long Revision { get; set; }
    public string Status { get; set; } = "";
    public string Source { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string ShowName { get; set; } = "";
    public string HallName { get; set; } = "";
    public string? VenueName { get; set; }
    public string? VenueAddress { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CancellationState { get; set; }
    public string? CancellationEligibility { get; set; }
    public DateTimeOffset? CancellationDeadline { get; set; }
    public string? CancellationDecisionNote { get; set; }
    public DateTimeOffset ScheduleTime { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? ConfirmedAtUtc { get; set; }
    public DateTimeOffset ServerUtc { get; set; }
    public string? ReferenceCode { get; set; }
    public long TotalAmount { get; set; }
    public long SubtotalAmount { get; set; }
    public long DiscountAmount { get; set; }
    public string? VoucherCode { get; set; }
    public List<LocalOrderSeat> Seats { get; set; } = [];
}

public sealed class LocalOrderSeat
{
    public int SeatId { get; set; }
    public string SeatName { get; set; } = "";
    public string? SeatTypeName { get; set; }
    public long Price { get; set; }
    public Guid? TicketId { get; set; }
    public string? TicketCode { get; set; }
    public string? QRCode { get; set; }
    public string? TicketStatus { get; set; }
    public DateTimeOffset? CheckInAtUtc { get; set; }
}

public sealed class LocalOrderPage
{
    public int Total { get; set; }
    public int Page { get; set; }
    public int AllCount { get; set; }
    public int SuccessCount { get; set; }
    public int PendingCount { get; set; }
    public List<LocalOrder> Items { get; set; } = [];
}

public sealed class LocalVoucherPreview
{
    public Guid HoldId { get; set; }
    public long Revision { get; set; }
    public string VoucherCode { get; set; } = "";
    public long SubtotalAmount { get; set; }
    public long DiscountAmount { get; set; }
    public long TotalAmount { get; set; }
}
