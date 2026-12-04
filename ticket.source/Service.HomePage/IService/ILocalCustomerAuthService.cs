using Lib.Utils;
using Model.HomePage;

namespace Service.HomePage.IService;

public interface ILocalCustomerAuthService
{
    Task<DataResponsive<LocalCustomerLoginData>> LoginAsync(LocalCustomerLoginRequest request, CancellationToken cancellationToken);
    Task<DataResponsive<LocalCustomerProfile>> ValidateAsync(int userId, string sessionId, CancellationToken cancellationToken);
    Task<DataResponsive> LogoutAsync(int userId, string sessionId, CancellationToken cancellationToken);
    Task<DataResponsive<LocalCustomerProfileDetails>> GetProfileAsync(int userId, string sessionId, CancellationToken cancellationToken);
    Task<DataResponsive> UpdateProfileAsync(int userId, string sessionId, LocalCustomerProfileUpdate request, CancellationToken cancellationToken);
    Task<DataResponsive> ChangePasswordAsync(int userId, string sessionId, LocalCustomerPasswordChange request, CancellationToken cancellationToken);
}
