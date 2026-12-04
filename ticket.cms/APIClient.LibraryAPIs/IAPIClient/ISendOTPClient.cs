using APIClient.LibraryAPIs.Models;

namespace APIClient.LibraryAPIs.IAPIClient
{
    public interface ISendOTPClient
    {
        Task<ClientResponse.LibraryAPIs.SendMailResponse> SendEmail(ClientRequest.LibraryAPIs.SendEmail requestData);
    }
}
