using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using Lib.Utils;
using Lib.Utils.Attributes;
using Lib.Utils.Extentions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using MySQLHelpers;
using Newtonsoft.Json.Linq;

namespace DataAccess.AdminAPI.DAOImpl
{
    [LogParameter, LogListOnlyOnDebug]
    public class UserRoleDAOImpl : IUserRoleDAO
    {
        private readonly IMySQLHelper dBCMS_Admin;
        private readonly IUsersDAO usersDAO;
        private readonly object context;
        private readonly string requestID;

        public UserRoleDAOImpl(
            IMySQLHelperFactory mySQLHelperFactory,
            IUsersDAO usersDAO,
            IHttpContextAccessor httpContextAccessor)
        {
            dBCMS_Admin = mySQLHelperFactory.GetOrAddDBHelper("CMS_Admin", ConnectionString.CMS_Admin);
            this.usersDAO = usersDAO;

            var userDataJson = httpContextAccessor.HttpContext?.User.FindFirst("UserData")?.Value;
            var currentUser = string.IsNullOrWhiteSpace(userDataJson)
                ? null
                : userDataJson.StringToObject<Users>();
            requestID = httpContextAccessor.HttpContext?.TraceIdentifier ?? Guid.NewGuid().ToString("N");
            context = new
            {
                UserID = currentUser?.UserID ?? 0,
                Username = currentUser?.Username ?? string.Empty,
                request_id = requestID
            };
        }

        public UserFunction CheckPermission(int userID, string actionName)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context = new
                    {
                        UserID = userID,
                        request_id = requestID
                    },
                    payload = new { ActionName = actionName }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_Auth_CheckPermission] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_Auth_CheckPermission", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_Auth_CheckPermission] p_json_output: {jsonOutput}");
            var permissionResult = jsonOutput
                ?.StringToObject<CmsProcedureResult<JToken>>();
            if (permissionResult?.ResponseCode != 1)
            {
                return new UserFunction();
            }

            var permissionToken = permissionResult?.Data;
            var permission = permissionToken?.Type == JTokenType.Array
                ? permissionToken.ToObject<List<CmsUserFunctionData>>()?.FirstOrDefault()
                : permissionToken?.ToObject<CmsUserFunctionData>();
            if (permission == null)
            {
                return new UserFunction();
            }

            var hasAccess = permission.IsAllowed && permission.IsGrant;
            return new UserFunction
            {
                UserID = permission.UserID,
                UserName = string.IsNullOrEmpty(permission.UserName) ? permission.Username : permission.UserName,
                FunctionID = permission.FunctionID,
                FunctionName = permission.FunctionName,
                ActionName = permission.ActionName,
                FatherID = permission.FatherID,
                FatherName = permission.FatherName,
                IsAllowed = permission.IsAllowed,
                IsGrant = hasAccess,
                IsInsert = hasAccess && permission.IsInsert,
                IsUpdate = hasAccess && permission.IsUpdate,
                IsDelete = hasAccess && permission.IsDelete,
                IsRead = hasAccess,
                IsAssigned = hasAccess,
                CreatedUserID = permission.CreatedUserID
            };
        }

        public int UserFunctionInsertList(int userID, string listRole, int createUserID, bool isAdmin)
        {
            var permissions = new List<object>();
            foreach (var role in listRole.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var values = role.Split(',', StringSplitOptions.TrimEntries);
                if (values.Length < 5 || !int.TryParse(values[0], out var functionID))
                {
                    continue;
                }

                var isGrant = bool.TryParse(values[1], out var hasGrant) && hasGrant;
                permissions.Add(new
                {
                    FunctionID = functionID,
                    IsRead = isGrant ? 1 : 0,
                    IsGrant = isGrant ? 1 : 0,
                    IsInsert = isGrant && bool.TryParse(values[2], out var isInsert) && isInsert ? 1 : 0,
                    IsUpdate = isGrant && bool.TryParse(values[3], out var isUpdate) && isUpdate ? 1 : 0,
                    IsDelete = isGrant && bool.TryParse(values[4], out var isDelete) && isDelete ? 1 : 0
                });
            }

            object payload;
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                payload = new { TargetUserID = userID, Permissions = permissions };
            }
            else
            {
                payload = new { TargetUserID = userID, IsAdministrator = isAdmin, Permissions = permissions };
            }
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new { context, payload }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_UserFunction_SaveMatrix] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_UserFunction_SaveMatrix", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_UserFunction_SaveMatrix] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }

        public int UserFunctionSaveMatrix(int userID, IReadOnlyCollection<UserFunction> permissionMatrix)
        {
            if (permissionMatrix == null || permissionMatrix.Count == 0)
            {
                return 1;
            }

            var permissions = permissionMatrix.Select(permission =>
            {
                var hasAccess = permission.IsGrant || permission.IsRead;
                return new
                {
                    permission.FunctionID,
                    IsGrant = hasAccess ? 1 : 0,
                    IsRead = hasAccess ? 1 : 0,
                    IsInsert = hasAccess && permission.IsInsert ? 1 : 0,
                    IsUpdate = hasAccess && permission.IsUpdate ? 1 : 0,
                    IsDelete = hasAccess && permission.IsDelete ? 1 : 0
                };
            }).ToList();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new { TargetUserID = userID, Permissions = permissions }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_UserFunction_SaveMatrix] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_UserFunction_SaveMatrix", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_UserFunction_SaveMatrix] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }

        public int UserFunctionInsertListByFunctionID(int functionID, string listRole, int createUserID)
        {
            var responseCode = 1;
            foreach (var role in listRole.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var values = role.Split(',', StringSplitOptions.TrimEntries);
                if (values.Length < 4 || !int.TryParse(values[0], out var targetUserID))
                {
                    continue;
                }

                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_json_input", Config.Serializer(new
                    {
                        context,
                        payload = new
                        {
                            TargetUserID = targetUserID,
                            Permissions = new[]
                            {
                                new
                                {
                                    FunctionID = functionID,
                                    IsRead = 1,
                                    IsGrant = 1,
                                    IsInsert = bool.TryParse(values[1], out var isInsert) && isInsert ? 1 : 0,
                                    IsUpdate = bool.TryParse(values[2], out var isUpdate) && isUpdate ? 1 : 0,
                                    IsDelete = bool.TryParse(values[3], out var isDelete) && isDelete ? 1 : 0
                                }
                            }
                        }
                    }))
                    .AddOutput("p_json_output", MySqlDbType.JSON)
                    .Build();

                NLogLogger.LogInfo($"[CMS_SP_UserFunction_SaveMatrix] p_json_input: {pars.GetValue<string>("p_json_input")}");
                dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_UserFunction_SaveMatrix", pars);
                var jsonOutput = pars.GetValue<string>("p_json_output");
                NLogLogger.LogInfo($"[CMS_SP_UserFunction_SaveMatrix] p_json_output: {jsonOutput}");
                var result = jsonOutput
                    ?.StringToObject<CmsProcedureResult<object>>();
                responseCode = result?.ResponseCode ?? -99;
                if (responseCode <= 0)
                {
                    return responseCode;
                }
            }

            return responseCode;
        }

        public int UserFunctionDelete(int userID, int functionID)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new
                    {
                        TargetUserID = userID,
                        Permissions = new[]
                        {
                            new
                            {
                                FunctionID = functionID,
                                IsRead = 0,
                                IsGrant = 0,
                                IsInsert = 0,
                                IsUpdate = 0,
                                IsDelete = 0
                            }
                        }
                    }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_UserFunction_SaveMatrix] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_UserFunction_SaveMatrix", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_UserFunction_SaveMatrix] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }

        public int UserFunctionDeleteList(int userID, string listFunction)
        {
            var permissions = listFunction
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(value => int.TryParse(value, out _))
                .Select(value => new
                {
                    FunctionID = int.Parse(value),
                    IsRead = 0,
                    IsGrant = 0,
                    IsInsert = 0,
                    IsUpdate = 0,
                    IsDelete = 0
                })
                .ToList();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new { TargetUserID = userID, Permissions = permissions }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_UserFunction_SaveMatrix] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_UserFunction_SaveMatrix", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_UserFunction_SaveMatrix] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }

        public int UserFunctionDeleteAll(int userID)
        {
            var permissions = UserFunction_GetByUserID(userID)
                .Select(permission => new
                {
                    permission.FunctionID,
                    IsRead = 0,
                    IsGrant = 0,
                    IsInsert = 0,
                    IsUpdate = 0,
                    IsDelete = 0
                })
                .ToList();
            if (permissions.Count == 0)
            {
                return 1;
            }

            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new { TargetUserID = userID, Permissions = permissions }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_UserFunction_SaveMatrix] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_UserFunction_SaveMatrix", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_UserFunction_SaveMatrix] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }

        public List<UserFunction> UserFunction_GetByUserID(int userID)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new { TargetUserID = userID, IncludeUnassigned = 0 }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_UserFunction_GetMatrix] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_UserFunction_GetMatrix", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_UserFunction_GetMatrix] p_json_output: {jsonOutput}");
            var permissionToken = jsonOutput
                ?.StringToObject<CmsProcedureResult<JToken>>()
                ?.Data;
            if (permissionToken?.Type == JTokenType.Object &&
                permissionToken["Items"] is JToken itemsToken)
            {
                permissionToken = itemsToken;
            }

            var permissions = permissionToken?.Type == JTokenType.Array
                ? permissionToken.ToObject<List<CmsUserFunctionData>>()
                : permissionToken?.Type == JTokenType.Object
                    ? new List<CmsUserFunctionData> { permissionToken.ToObject<CmsUserFunctionData>()! }
                    : null;
            return permissions?.Select(permission =>
            {
                var hasAccess = permission.IsGrant;
                return new UserFunction
                {
                    UserID = permission.UserID,
                    UserName = string.IsNullOrEmpty(permission.UserName) ? permission.Username : permission.UserName,
                    FunctionID = permission.FunctionID,
                    FunctionName = permission.FunctionName,
                    ActionName = permission.ActionName,
                    FatherID = permission.FatherID,
                    FatherName = permission.FatherName,
                    IsAllowed = hasAccess,
                    IsGrant = hasAccess,
                    IsInsert = hasAccess && permission.IsInsert,
                    IsUpdate = hasAccess && permission.IsUpdate,
                    IsDelete = hasAccess && permission.IsDelete,
                    IsRead = hasAccess,
                    IsAssigned = permission.IsAssigned || hasAccess,
                    CreatedUserID = permission.CreatedUserID
                };
            }).ToList() ?? new List<UserFunction>();
        }

        public List<UserFunction> GetListUser_ByRoleFunctionID(int functionID, int isGrant)
        {
            var results = new List<UserFunction>();
            foreach (var user in usersDAO.GetListUsers(string.Empty, 1, -1))
            {
                var permission = UserFunction_GetByUserID(user.UserID)
                    .FirstOrDefault(item => item.FunctionID == functionID);
                if (permission == null ||
                    (isGrant == 1 && !permission.IsGrant) ||
                    (isGrant == 0 && permission.IsGrant))
                {
                    continue;
                }

                permission.UserName = user.Username;
                results.Add(permission);
            }

            return results;
        }
    }
}
