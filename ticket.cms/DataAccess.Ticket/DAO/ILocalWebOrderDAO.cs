namespace DataAccess.Ticket.DAO;

public interface ILocalWebOrderDAO
{
    Task<(int HttpStatus, int Code, string Message, string? Json)> CancellationRequestsAsync(int page, CancellationToken cancellationToken);
    Task<(int HttpStatus, int Code, string Message, string? Json)> DecideCancellationAsync(Guid orderId, Guid requestId, string state, string? note, string? reference, int actorId, string actor, CancellationToken cancellationToken);
    Task<(int HttpStatus, int Code, string Message, string? Json)> VnpayAttemptAsync(Guid orderId, int actorId, string actor, CancellationToken cancellationToken);
    Task<(int HttpStatus, int Code, string Message, string? Json)> ListAsync(int page, CancellationToken cancellationToken);
    Task<(int HttpStatus, int Code, string Message, string? Json)> ConfirmAsync(Guid orderId, Guid requestId, long revision, int actorId, string actor, long amount, string reference, string reason, CancellationToken cancellationToken);
    Task<(int HttpStatus, int Code, string Message, string? Json)> GateGrantsAsync(CancellationToken cancellationToken);
    Task<(int HttpStatus, int Code, string Message, string? Json)> RevokeAsync(Guid ticketId, Guid requestId, string reason, int actorId, string actor, CancellationToken cancellationToken);
    Task<(int HttpStatus, int Code, string Message, string? Json)> SetGateGrantAsync(int staffId, int scheduleId, bool active, DateTime expiresAtUtc, Guid requestId, string reason, int actorId, string actor, CancellationToken cancellationToken);
}
