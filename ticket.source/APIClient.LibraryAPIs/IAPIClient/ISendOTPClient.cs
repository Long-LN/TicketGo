using APIClient.LibraryAPIs.Models;

namespace APIClient.LibraryAPIs.IAPIClient
{
    public interface ISendOTPClient
    {
        Task<ClientResponse.LibraryAPIs.SendMailResponse> SendEmail(ClientRequest.LibraryAPIs.SendEmail requestData);
        Task<ClientResponse.LibraryAPIs.SMSOTP> SendSMS(ClientRequest.LibraryAPIs.SendOTP requestData);
        Task<ClientResponse.LibraryAPIs.ZaloOTPSendMessage_ResponseData> SendZaloOTP(ClientRequest.LibraryAPIs.SendZaloOTP requestData);
    }
}
