namespace DataAccess.Ticket.DAO;

public enum LocalOrderOperation { Create, Cancel, Get, List }

public interface ILocalOrderDAO
{
    Task<(int HttpStatus, int ResponseCode, string Message, string? Json)> TicketOrdersAsync(int userId, string sessionId, int page, string filter, CancellationToken cancellationToken);
    Task<(int HttpStatus, int ResponseCode, string Message, string? Json)> RequestCancellationAsync(int userId, string sessionId, Guid orderId, Guid requestId, string reason, CancellationToken cancellationToken);
    Task<(int HttpStatus, int ResponseCode, string Message, string? Json)> VoucherAsync(bool preview, int userId, string sessionId, Guid holdId, Guid requestId, long revision, string voucherCode, CancellationToken cancellationToken);
    Task<(int HttpStatus, int ResponseCode, string Message, string? Json)> ExecuteAsync(LocalOrderOperation operation, int userId, string sessionId, Guid targetId, Guid requestId, long revision, int page, CancellationToken cancellationToken);
}
