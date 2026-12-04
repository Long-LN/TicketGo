using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using Lib.Utils;
using Lib.Utils.Extentions;
using Microsoft.AspNetCore.Http;
using MySQLHelpers;
using MySqlConnector;
using Lib.Utils.Attributes;

namespace DataAccess.AdminAPI.DAOImpl
{
    [LogParameter, LogListOnlyOnDebug]
    public class UsersLogDAOImpl : IUsersLogDAO
    {
        private readonly IMySQLHelper dBCMS_Admin;
        private readonly object context;

        public UsersLogDAOImpl(IMySQLHelperFactory mySQLHelperFactory, IHttpContextAccessor httpContextAccessor)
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

        public int InsertUsersLog(UsersLog log)
        {
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("@_UserID", log.UserID)
                    .AddInput("@_FunctionID", log.FunctionID)
                    .AddInput("@_FunctionName", log.FunctionName)
                    .AddInput("@_Description", log.Description)
                    .AddInput("@_LogType", log.LogType)
                    .AddInput("@_ClientIP", log.ClientIP)
                    .AddOutput("@_ResponseCode", MySqlDbType.Int32)
                    .Build();

                dBCMS_Admin.ExecuteNonQuerySP("SP_UserLogs_Insert", pars);
                return pars.GetValue<int>("@_ResponseCode");
            }
            catch (Exception ex)
            {
                NLogLogger.LogInfo(ex.ToString());
                return -6699;
            }
        }

        public List<UsersLog> GetListUsersLog(DateTime fromDate, DateTime toDate, int userID, int functionID)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new
                    {
                        FromDate = fromDate,
                        ToDate = toDate,
                        UserID = userID <= 0 ? (int?)null : userID,
                        FunctionID = functionID <= 0 ? (int?)null : functionID,
                        Keyword = string.Empty,
                        PageSize = 100000,
                        PageIndex = 1
                    }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_UserLogs_GetList] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_UserLogs_GetList", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_UserLogs_GetList] p_json_output: {jsonOutput}");
            var usersLogs = jsonOutput
                ?.StringToObject<CmsProcedureResult<CmsPagedData<CmsUsersLogData>>>()
                ?.Data
                ?.Items;
            return usersLogs?.Select(log => new UsersLog
            {
                LogID = log.LogID,
                UserID = log.UserID,
                FunctionID = log.FunctionID,
                CreatedTime = log.CreatedTime,
                Description = log.Description,
                LogType = log.LogType,
                Fullname = log.FullName,
                FunctionName = log.FunctionName,
                ClientIP = log.ClientIP,
                Username = log.Username
            }).ToList() ?? new List<UsersLog>();
        }

        public int DeleteUsersLog(DateTime fromDate, DateTime toDate, int userID, int functionID)
        {
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_json_input", Config.Serializer(new
                    {
                        context,
                        payload = new
                        {
                            FromDate = fromDate,
                            ToDate = toDate,
                            UserID = userID <= 0 ? (int?)null : userID,
                            FunctionID = functionID <= 0 ? (int?)null : functionID
                        }
                    }))
                    .AddOutput("p_json_output", MySqlDbType.JSON)
                    .Build();

                NLogLogger.LogInfo($"[CMS_SP_UserLogs_Delete] p_json_input: {pars.GetValue<string>("p_json_input")}");
                dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_UserLogs_Delete", pars);
                var jsonOutput = pars.GetValue<string>("p_json_output");
                NLogLogger.LogInfo($"[CMS_SP_UserLogs_Delete] p_json_output: {jsonOutput}");
                var result = jsonOutput
                    ?.StringToObject<CmsProcedureResult<object>>();
                return result?.ResponseCode ?? -6699;
            }
            catch (Exception ex)
            {
                NLogLogger.LogInfo(ex.ToString());
                return -6699;
            }
        }
    }
}
