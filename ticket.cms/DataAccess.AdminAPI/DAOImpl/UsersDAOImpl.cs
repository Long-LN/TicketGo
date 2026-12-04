using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using Lib.Utils;
using Lib.Utils.Attributes;
using Lib.Utils.Extentions;
using Microsoft.AspNetCore.Http;
using MySqlConnector;
using MySQLHelpers;

namespace DataAccess.AdminAPI.DAOImpl
{
    [LogParameter, LogListOnlyOnDebug]
    public class UsersDAOImpl : IUsersDAO
    {
        private readonly IMySQLHelper dBCMS_Admin;
        private readonly object context;

        public UsersDAOImpl(IMySQLHelperFactory mySQLHelperFactory, IHttpContextAccessor httpContextAccessor)
        {
            dBCMS_Admin = mySQLHelperFactory.GetOrAddDBHelper("CMS_Admin", ConnectionString.CMS_Admin);

            var userDataJson = httpContextAccessor.HttpContext?.User.FindFirst("UserData")?.Value;
            var currentUser = string.IsNullOrWhiteSpace(userDataJson)
                ? null
                : userDataJson.StringToObject<Users>();
            context = new
            {
                UserID = currentUser?.UserID ?? 0,
                Username = currentUser?.Username ?? string.Empty,
                request_id = httpContextAccessor.HttpContext?.TraceIdentifier ?? Guid.NewGuid().ToString("N")
            };
        }

        public int Authentication(string username, string password)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new { Username = username, Password = password }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_User_Authenticate] p_json_input: {Config.Serializer(new
            {
                context,
                payload = new { Username = username, Password = "***" }
            })}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_User_Authenticate", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_User_Authenticate] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }

        public Users SelectByUserID(int userID)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new
                    {
                        TargetUserID = userID,
                        TargetUsername = string.Empty
                    }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_User_GetDetail] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_User_GetDetail", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_User_GetDetail] p_json_output: {jsonOutput}");
            var result = jsonOutput?.StringToObject<CmsProcedureResult<CmsUserDetailData>>();
            if (result?.Data == null)
            {
                return new Users();
            }

            return new Users
            {
                UserID = result.Data.UserID,
                Username = result.Data.Username,
                Email = result.Data.Email,
                FullName = result.Data.FullName,
                Password = result.Data.Password,
                IsAdministrator = result.Data.IsAdministrator,
                CreatedTime = result.Data.CreatedTime,
                CreatedUser = result.Data.CreatedUser,
                Status = result.Data.Status,
                IsLock = result.Data.IsLock
            };
        }

        public Users GetByUsername(string username)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new
                    {
                        TargetUserID = 0,
                        TargetUsername = username
                    }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_User_GetDetail] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_User_GetDetail", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_User_GetDetail] p_json_output: {jsonOutput}");
            var result = jsonOutput?.StringToObject<CmsProcedureResult<CmsUserDetailData>>();
            if (result?.Data == null)
            {
                return new Users();
            }

            return new Users
            {
                UserID = result.Data.UserID,
                Username = result.Data.Username,
                Email = result.Data.Email,
                FullName = result.Data.FullName,
                Password = result.Data.Password,
                IsAdministrator = result.Data.IsAdministrator,
                CreatedTime = result.Data.CreatedTime,
                CreatedUser = result.Data.CreatedUser,
                Status = result.Data.Status,
                IsLock = result.Data.IsLock
            };
        }

        public List<Users> GetListUsers(string keyword, int isActive, int isGrant)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new
                    {
                        Keyword = keyword,
                        Status = isActive < 0 ? (int?)null : isActive,
                        IsGrant = isGrant < 0 ? (int?)null : isGrant,
                        PageSize = 100000,
                        PageIndex = 1
                    }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_User_GetList] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_User_GetList", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_User_GetList] p_json_output: {jsonOutput}");
            var users = jsonOutput
                ?.StringToObject<CmsProcedureResult<CmsPagedData<CmsUserDetailData>>>()
                ?.Data
                ?.Items;
            return users?.Select(user => new Users
            {
                UserID = user.UserID,
                Username = user.Username,
                Email = user.Email,
                FullName = user.FullName,
                Password = user.Password,
                IsAdministrator = user.IsAdministrator,
                CreatedTime = user.CreatedTime,
                CreatedUser = user.CreatedUser,
                Status = user.Status,
                IsLock = user.IsLock
            }).ToList() ?? new List<Users>();
        }

        public List<Users> GetAllUserByStatus(int status)
        {
            return GetListUsers(string.Empty, status, -1);
        }

        public int UpdateUsers(Users users)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new { context, payload = users }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_User_Save] p_json_input: {Config.Serializer(new
            {
                context,
                payload = new
                {
                    users.UserID,
                    users.Username,
                    users.Email,
                    users.FullName,
                    Password = string.IsNullOrEmpty(users.Password) ? users.Password : "***",
                    users.IsAdministrator,
                    users.CreatedTime,
                    users.CreatedUser,
                    users.Status,
                    users.IsLock
                }
            })}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_User_Save", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_User_Save] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }

        public int DelleteUsers(int userID)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new { UserID = userID }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_User_Delete] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_User_Delete", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_User_Delete] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }

        public int UpdateActiveUser(int userID)
        {
            var user = SelectByUserID(userID);
            if (user.UserID <= 0)
            {
                return -50;
            }

            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new
                    {
                        user.UserID,
                        user.Username,
                        user.Email,
                        user.FullName,
                        Status = !user.Status,
                        user.IsAdministrator,
                        user.IsLock
                    }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_User_Save] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_User_Save", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_User_Save] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }

        public int ChangePassword(string userName, string passwordOld, string passwordNew)
        {
            var targetUser = GetByUsername(userName);
            if (targetUser == null || targetUser.UserID <= 0)
            {
                return -1;
            }

            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new
                    {
                        targetUser.UserID,
                        Username = targetUser.Username,
                        targetUser.Email,
                        targetUser.FullName,
                        targetUser.IsAdministrator,
                        targetUser.CreatedTime,
                        targetUser.CreatedUser,
                        targetUser.Status,
                        targetUser.IsLock,
                        PasswordOld = passwordOld,
                        Password = passwordNew
                    }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_User_Save] p_json_input: {Config.Serializer(new
            {
                context,
                payload = new
                {
                    targetUser.UserID,
                    Username = targetUser.Username,
                    targetUser.Email,
                    targetUser.FullName,
                    targetUser.IsAdministrator,
                    targetUser.CreatedTime,
                    targetUser.CreatedUser,
                    targetUser.Status,
                    targetUser.IsLock,
                    PasswordOld = "***",
                    Password = "***"
                }
            })}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_User_Save", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_User_Save] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }

        public int UpdateUserLock(int userID, bool isLock)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new { UserID = userID, IsLock = isLock }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_User_Save] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_User_Save", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_User_Save] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }
    }
}
