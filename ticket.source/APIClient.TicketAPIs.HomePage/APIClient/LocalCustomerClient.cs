using APIClient.TicketAPIs.HomePage.IAPIClient;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.HomePage;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace APIClient.TicketAPIs.HomePage.APIClient;

public sealed class LocalCustomerClient : ILocalCustomerClient
{
    private readonly HttpClient client;

    public LocalCustomerClient(HttpClient client)
    {
        this.client = client;
    }

    public async Task<(int StatusCode, DataResponsive<LocalCustomerLoginData> Result)> LoginAsync(LocalCustomerLoginRequest request, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "v1.0/local-customer/login") { Content = JsonContent.Create(request) };
        return await SendAsync<DataResponsive<LocalCustomerLoginData>>(message, cancellationToken);
    }

    public async Task<(int StatusCode, DataResponsive<LocalCustomerProfile> Result)> SessionAsync(string token, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, "v1.0/local-customer/session");
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await SendAsync<DataResponsive<LocalCustomerProfile>>(message, cancellationToken);
    }

    public async Task<(int StatusCode, DataResponsive Result)> LogoutAsync(string token, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "v1.0/local-customer/logout");
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await SendAsync<DataResponsive>(message, cancellationToken);
    }

    public async Task<(int StatusCode, DataResponsive<LocalCustomerProfileDetails> Result)> ProfileAsync(string token, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, "v1.0/local-customer/profile");
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await SendAsync<DataResponsive<LocalCustomerProfileDetails>>(message, cancellationToken);
    }

    public async Task<(int StatusCode, DataResponsive Result)> UpdateProfileAsync(LocalCustomerProfileUpdate request, string token, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "v1.0/local-customer/profile") { Content = JsonContent.Create(request) };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await SendAsync<DataResponsive>(message, cancellationToken);
    }

    public async Task<(int StatusCode, DataResponsive Result)> PasswordAsync(LocalCustomerPasswordChange request, string token, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "v1.0/local-customer/password") { Content = JsonContent.Create(request) };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await SendAsync<DataResponsive>(message, cancellationToken);
    }

    private async Task<(int StatusCode, T Result)> SendAsync<T>(HttpRequestMessage message, CancellationToken cancellationToken) where T : Lib.Utils.Models.ResponseData, new()
    {
        // The legacy helper discards non-200 envelopes and some overloads log bodies/tokens.
        // Preserve 401/429/503 here without a payload log or a retry of credential/session writes.
        try
        {
            using var response = await client.SendAsync(message, cancellationToken);
            var result = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
            if (result != null)
            {
                return ((int)response.StatusCode, result);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            NLogLogger.LogWarning("Local customer HTTP dependency failed; payload omitted.");
        }
        var unavailable = new T { ResponseCode = EResponseCode.EXCEPTION.Id, Description = "Chưa kết nối được dịch vụ tài khoản local." };
        return (503, unavailable);
    }
}
