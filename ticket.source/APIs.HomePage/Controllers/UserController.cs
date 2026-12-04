using APIs.HomePage.Helpers;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Model.HomePage;
using Service.HomePage.IService;
using Services.Common.IService;

namespace APIs.HomePage.Controllers
{
    [Route("v{version:apiVersion}/[action]")]
    [ApiVersion("1.0")]
    [ValidateModel]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly IUserService userService;
        private readonly IAccessTokenService accessTokenService;

        public UserController(IUserService userService, IAccessTokenService accessTokenService)
        {
            this.userService = userService;
            this.accessTokenService = accessTokenService;
        }

        [HttpPost]
        public async Task<DataResponsive<UserAuthenticate_ResponseData>> Authenticate([FromBody] UserAuthenticate_RequestData requestData)
        {
            requestData.ClientIP = HttpContext.ClientIP();
            return await userService.Authenticate(requestData);
        }

        [HttpPost]
        [Authorize]
        public async Task<DataResponsive> ChangePassword([FromBody] UserChangePassword_RequestData requestData)
        {
            requestData.UserId = User.GetID();
            return await userService.ChangePassword(requestData);
        }

        [HttpPost]
        public async Task<DataResponsive> CheckExists([FromBody] UserCheckExists_RequestData requestData) => await userService.CheckExists(requestData);

        [HttpPost]
        public async Task<DataResponsive<UserForgotPassword_ResponseData>> ForgotPassword([FromBody] UserForgotPassword_RequestData requestData) => await userService.ForgotPassword(requestData);

        [Authorize]
        [HttpPost]
        public async Task<DataResponsive<UserGetAccountInfo_ResponseData>> GetAccountInfo([FromBody] UserGetAccountInfo_RequestData requestData) => await userService.GetAccountInfo(requestData);

        [HttpPost]
        public async Task<DataResponsive<UserSecureBase_ResponseData>> Register([FromBody] UserRegister_RequestData requestData) => await userService.Register(requestData);

        [HttpPost]
        public async Task<DataResponsive> VerifyEmail([FromBody] UserVerifyEmail_RequestData requestData) => await userService.VerifyEmail(requestData);

        [HttpPost]
        public async Task<DataResponsive> ResendVerifyEmail([FromBody] UserResendVerifyEmail_RequestData requestData) => await userService.ResendVerifyEmail(requestData);

        [HttpPost]
        public async Task<DataResponsive> ResendOTP([FromBody] UserResendOTP_RequestData requestData) => await userService.ResendOTP(requestData);

        [HttpPost]
        public async Task<DataResponsive> ResetPassword([FromBody] UserResetPassword_RequestData requestData) => await userService.ResetPassword(requestData);

        [Authorize]
        [HttpPost]
        public async Task<DataResponsive> UpdateProfile([FromBody] UserUpdateProfile_RequestData requestData)
        {
            requestData.UserId = (int)User.GetID();
            return await userService.UpdateProfile(requestData);
        }

        [HttpPost]
        public async Task<DataResponsive<UserAuthenticate_ResponseData>> RefeshToken([FromBody] CheckTokenValid_RequestData requestData)
        {
            var responseData = new DataResponsive<UserAuthenticate_ResponseData>();
            var returnData = new UserAuthenticate_ResponseData();
            try
            {
                var checkAccessToken = await accessTokenService.CheckAccessToken(new Services.Common.Models.CheckAccessToken_RequestData()
                {
                    AccessToken = requestData.AccessToken,
                    UserID = requestData.UserId,
                    DeviceDetail = requestData.DeviceDetail
                });

                if (!checkAccessToken.Status)
                {
                    responseData.returnData(checkAccessToken.ResponseCode, checkAccessToken.Description);
                    NLogLogger.LogInfo($"responseData: {responseData}");
                    return responseData;
                }

                var checkTokenValid = await userService.CheckTokenValid(requestData);
                if (checkTokenValid == null || !checkTokenValid.Status)
                {
                    responseData.returnData(EResponseCode.ACCESSTOKEN_INVALID);
                    NLogLogger.LogInfo($"responseData: {responseData}");
                    return responseData;
                }

                var newToken = await accessTokenService.GenerateJwtToken(new Services.Common.Models.CheckAccessToken_RequestData()
                {
                    AccessToken = requestData.AccessToken,
                    UserID = requestData.UserId,
                    DeviceDetail = requestData.DeviceDetail
                });
                returnData.ShortAccessToken = newToken;
                returnData.RefreshToken = requestData.AccessToken;
                responseData.returnData(returnData, EResponseCode.SUCCESS);
                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION, "Có lỗi xảy ra trong quá trình xử lý");
                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }

        }
    }
}
