namespace DataAccess.Ticket.DAO;

public enum LocalBookingOperation
{
    Snapshot,
    Selection,
    Release
}

public interface ILocalBookingDAO
{
    Task<(int HttpStatus, int ResponseCode, string Message, string? SnapshotJson)> ExecuteAsync(LocalBookingOperation operation, int userId, string sessionId, int scheduleId, int[]? seatIds, Guid holdId, Guid requestId, long expectedRevision, CancellationToken cancellationToken);
    Task ExpireAsync(CancellationToken cancellationToken);
}
