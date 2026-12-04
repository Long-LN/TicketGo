using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO;

public interface ILocalCustomerAuthDAO
{
    Task<LocalCustomerCredential?> FindCredentialAsync(string username, CancellationToken cancellationToken);
    Task<LocalCustomerSessionRow?> CreateSessionAsync(int userId, string expectedPasswordHash, string sessionId, DateTime expiresAtUtc, CancellationToken cancellationToken);
    Task<LocalCustomerSessionRow?> ValidateSessionAsync(int userId, string sessionId, CancellationToken cancellationToken);
    Task RevokeSessionAsync(int userId, string sessionId, CancellationToken cancellationToken);
    Task<LocalCustomerProfileRow?> GetProfileAsync(int userId, string sessionId, CancellationToken cancellationToken);
    Task<LocalCustomerCredential?> GetOwnCredentialAsync(int userId, string sessionId, CancellationToken cancellationToken);
    Task<(int Code, string Message)> UpdateProfileAsync(LocalCustomerProfileWrite request, CancellationToken cancellationToken);
    Task<(int Code, string Message)> ChangePasswordAsync(int userId, string sessionId, string expectedHash, string newHash, CancellationToken cancellationToken);
}
