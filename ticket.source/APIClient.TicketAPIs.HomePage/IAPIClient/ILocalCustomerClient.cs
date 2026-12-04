using Lib.Utils;
using Model.HomePage;

namespace APIClient.TicketAPIs.HomePage.IAPIClient;

public interface ILocalCustomerClient
{
    Task<(int StatusCode, DataResponsive<LocalCustomerLoginData> Result)> LoginAsync(LocalCustomerLoginRequest request, CancellationToken cancellationToken);
    Task<(int StatusCode, DataResponsive<LocalCustomerProfile> Result)> SessionAsync(string token, CancellationToken cancellationToken);
    Task<(int StatusCode, DataResponsive Result)> LogoutAsync(string token, CancellationToken cancellationToken);
    Task<(int StatusCode, DataResponsive<LocalCustomerProfileDetails> Result)> ProfileAsync(string token, CancellationToken cancellationToken);
    Task<(int StatusCode, DataResponsive Result)> UpdateProfileAsync(LocalCustomerProfileUpdate request, string token, CancellationToken cancellationToken);
    Task<(int StatusCode, DataResponsive Result)> PasswordAsync(LocalCustomerPasswordChange request, string token, CancellationToken cancellationToken);
}
