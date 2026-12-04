using Lib.Utils;
using System.Text.Json;

namespace APIClient.Ticket.Admin.IAPIClient;

public interface ILocalWebOrderClient
{
    Task<(int Status, DataResponsive<JsonElement?> Result)> CancellationRequestsAsync(int page, CancellationToken cancellationToken);
    Task<(int Status, DataResponsive<JsonElement?> Result)> DecideCancellationAsync(LocalWebCancellationDecision request, CancellationToken cancellationToken);
    Task<(int Status, DataResponsive<JsonElement?> Result)> VnpayAttemptAsync(Guid orderId, CancellationToken cancellationToken);
    Task<(int Status, DataResponsive<JsonElement?> Result)> ListAsync(int page, CancellationToken cancellationToken);
    Task<(int Status, DataResponsive<JsonElement?> Result)> ConfirmAsync(LocalWebOrderConfirmation request, CancellationToken cancellationToken);
    Task<(int Status, DataResponsive<JsonElement?> Result)> GateGrantsAsync(CancellationToken cancellationToken);
    Task<(int Status, DataResponsive<JsonElement?> Result)> RevokeAsync(LocalWebTicketRevoke request, CancellationToken cancellationToken);
    Task<(int Status, DataResponsive<JsonElement?> Result)> SetGateGrantAsync(LocalWebGateGrant request, CancellationToken cancellationToken);
}

public sealed class LocalWebOrderConfirmation
{
    public Guid OrderId { get; set; }
    public Guid RequestId { get; set; }
    public long Revision { get; set; }
    public long Amount { get; set; }
    public string Reference { get; set; } = "";
    public string Reason { get; set; } = "";
}

public sealed class LocalWebGateGrant
{
    public int StaffId { get; set; }
    public int ScheduleId { get; set; }
    public bool Active { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public Guid RequestId { get; set; }
    public string Reason { get; set; } = "";
}

public sealed class LocalWebCancellationDecision
{
    public Guid OrderId { get; set; }
    public Guid RequestId { get; set; }
    public string State { get; set; } = "";
    public string? Note { get; set; }
    public string? Reference { get; set; }
}

public sealed class LocalWebTicketRevoke
{
    public Guid TicketId { get; set; }
    public Guid RequestId { get; set; }
    public string Reason { get; set; } = "";
}
