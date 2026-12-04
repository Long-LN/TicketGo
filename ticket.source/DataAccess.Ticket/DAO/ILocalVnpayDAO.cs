using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO;

public interface ILocalVnpayDAO
{
    Task<(int HttpStatus, int Code, string Message, string? Json)> AttemptAsync(int userId, string sessionId, Guid orderId, Guid requestId, long revision, bool create, CancellationToken cancellationToken);
    Task<(string Code, string Message)> RecordReceiptAsync(LocalVnpayReceiptRecord receipt, CancellationToken cancellationToken);
}
