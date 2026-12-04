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
    public class ErrorLogDAOImpl : IErrorLogDAO
    {
        private readonly IMySQLHelper dBCMS_Admin;
        private readonly object context;

        public ErrorLogDAOImpl(IMySQLHelperFactory mySQLHelperFactory, IHttpContextAccessor httpContextAccessor)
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

        public List<ErrorLog> GetErrorLog(DateTime fromDate, DateTime toDate, int page = 1, int pageSize = 100000)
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
                            Keyword = string.Empty,
                            PageSize = pageSize,
                            PageIndex = page
                        }
                    }))
                    .AddOutput("p_json_output", MySqlDbType.JSON)
                    .Build();

                NLogLogger.LogInfo($"[CMS_SP_ErrorLog_GetList] p_json_input: {pars.GetValue<string>("p_json_input")}");
                dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_ErrorLog_GetList", pars);
                var jsonOutput = pars.GetValue<string>("p_json_output");
                NLogLogger.LogInfo($"[CMS_SP_ErrorLog_GetList] p_json_output: {jsonOutput}");
                var errorLogPage = jsonOutput
                    ?.StringToObject<CmsProcedureResult<CmsPagedData<CmsErrorLogData>>>()
                    ?.Data;
                var errorLogs = errorLogPage?.Items;
                return errorLogs?.Select(log => new ErrorLog
                {
                    ErrorLogID = log.ID > 0 ? log.ID : log.ErrorLogID,
                    ErrorTime = log.CreatedAt == default ? log.ErrorTime : log.CreatedAt,
                    UserName = string.IsNullOrWhiteSpace(log.UserName)
                        ? log.InputPayload?["context"]?["Username"]?.ToString() ?? string.Empty
                        : log.UserName,
                    HostName = string.IsNullOrWhiteSpace(log.HostName) ? log.TraceID : log.HostName,
                    ErrorNumber = log.ErrorNumber,
                    ErrorCode = int.TryParse(log.ErrorCode, out var errorCode) ? errorCode : 0,
                    ErrorSeverity = log.ErrorSeverity,
                    ErrorState = log.ErrorState != 0
                        ? log.ErrorState
                        : int.TryParse(log.SqlState, out var errorState) ? errorState : 0,
                    ErrorProcedure = string.IsNullOrWhiteSpace(log.ErrorProcedure)
                        ? log.ProcedureName
                        : log.ErrorProcedure,
                    ErrorLine = log.ErrorLine,
                    ErrorMessage = log.ErrorMessage,
                    Counter = log.Counter > 0 ? log.Counter : errorLogPage?.TotalRecords ?? 0
                }).ToList() ?? new List<ErrorLog>();
            }
            catch (Exception ex)
            {
                NLogLogger.LogInfo(ex.ToString());
                return new List<ErrorLog>();
            }
        }

        public int Delete(DateTime fromDate, DateTime toDate)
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
                            ToDate = toDate
                        }
                    }))
                    .AddOutput("p_json_output", MySqlDbType.JSON)
                    .Build();

                NLogLogger.LogInfo($"[CMS_SP_ErrorLog_Delete] p_json_input: {pars.GetValue<string>("p_json_input")}");
                dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_ErrorLog_Delete", pars);
                var jsonOutput = pars.GetValue<string>("p_json_output");
                NLogLogger.LogInfo($"[CMS_SP_ErrorLog_Delete] p_json_output: {jsonOutput}");
                var result = jsonOutput
                    ?.StringToObject<CmsProcedureResult<object>>();
                return result?.ResponseCode ?? -99;
            }
            catch (Exception ex)
            {
                NLogLogger.LogInfo(ex.ToString());
                return -99;
            }
        }
    }
}
