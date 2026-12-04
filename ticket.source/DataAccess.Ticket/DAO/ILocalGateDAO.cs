namespace DataAccess.Ticket.DAO;

public enum LocalGateOperation { CreateSession, Logout, Schedules, Validate, Confirm, History, Stats }

public interface ILocalGateDAO
{
    Task<(int StaffId, string PasswordHash)?> FindCredentialAsync(string username, CancellationToken cancellationToken);
    Task<(int HttpStatus, int Code, string Message, string? Json)> ExecuteAsync(LocalGateOperation operation, string tokenHash, int scheduleId, string qrCode, Guid requestId, int page, int staffId, string passwordHash, CancellationToken cancellationToken);
    Task<(int HttpStatus, int Code, string Message, string? Json)> ReadAsync(string operation, string tokenHash, int scheduleId, string keyword, long eventId, int page, CancellationToken cancellationToken);
}
