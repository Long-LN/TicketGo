using Lib.Utils;
using Services.Common.Models;

namespace Services.Common.IService
{
    public interface IAccessTokenService
    {
        Task<DataResponsive> CheckAccessToken(CheckAccessToken_RequestData requestData);
        Task<string> GenerateJwtToken(CheckAccessToken_RequestData requestData);
        Task<DataResponsive> InsertUpdateAccessToken(CheckAccessToken_RequestData requestData);
    }
}