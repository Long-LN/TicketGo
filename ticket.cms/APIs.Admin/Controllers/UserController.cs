using Lib.Utils;
using Lib.Utils.Models;
using APIs.Admin.Helpers;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Service.Admin.IService;

namespace APIs.Admin.Controllers
{
    [Route("v{version:apiVersion}/[action]")]
    [ApiVersion("1.0")]
    [ValidateModel]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly IUserService userService;

        public UserController(IUserService userService)
        {
            this.userService = userService;
        }

        [HttpPost]
        public async Task<DataResponsive<UserGetList_ResponseData>> GetListUser([FromBody] UserGetList_RequestData requestData)
        {
            var response = await userService.GetListUser(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<UserGetById_ResponseData>> GetUserById([FromBody] UserGetById_RequestData requestData)
        {
            var response = await userService.GetUserById(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<UserInsert_ResponseData>> InsertUser([FromBody] UserInsert_RequestData requestData)
        {
            var response = await userService.InsertUser(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> UpdateUser([FromBody] UserUpdate_RequestData requestData)
        {
            var response = await userService.UpdateUser(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> ChangeUserStatus([FromBody] UserChangeStatus_RequestData requestData)
        {
            var response = await userService.ChangeUserStatus(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> DeleteUser([FromBody] UserDelete_RequestData requestData)
        {
            var response = await userService.DeleteUser(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> ResetUserPassword([FromBody] UserResetPassword_RequestData requestData)
        {
            var response = await userService.ResetUserPassword(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<UserGetOrderHistory_ResponseData>> GetUserOrderHistory([FromBody] UserGetOrderHistory_RequestData requestData)
        {
            var response = await userService.GetUserOrderHistory(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> BatchUpdateUserLimit([FromBody] UserBatchUpdateLimit_RequestData requestData)
        {
            return await userService.BatchUpdateUserLimit(requestData);
        }
    }
}
