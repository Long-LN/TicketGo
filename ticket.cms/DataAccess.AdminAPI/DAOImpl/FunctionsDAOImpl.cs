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
    public class FunctionsDAOImpl : IFunctionsDAO
    {
        private readonly IMySQLHelper dBCMS_Admin;
        private readonly object context;

        public FunctionsDAOImpl(IMySQLHelperFactory mySQLHelperFactory, IHttpContextAccessor httpContextAccessor)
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

        public Functions GetFunctionByFunctionID(int functionID)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new
                    {
                        TargetFunctionID = functionID,
                        TargetActionName = string.Empty
                    }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_Function_GetDetail] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_Function_GetDetail", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_Function_GetDetail] p_json_output: {jsonOutput}");
            var function = jsonOutput
                ?.StringToObject<CmsProcedureResult<CmsFunctionData>>()
                ?.Data;
            if (function == null)
            {
                return new Functions();
            }

            return new Functions
            {
                FunctionID = function.FunctionID,
                FunctionName = function.FunctionName,
                Url = function.Url,
                IsDisplay = function.IsDisplay,
                NewStatus = function.NewStatus,
                IsActive = function.IsActive,
                CreatedTime = function.CreatedTime,
                ParentID = function.ParentID,
                FatherName = string.IsNullOrWhiteSpace(function.ParentName)
                    ? function.FatherName
                    : function.ParentName,
                Order = function.OrderNo,
                CssIcon = function.CssIcon,
                Counter = function.Counter,
                IsReport = function.IsReport,
                ActionName = function.ActionName ?? string.Empty
            };
        }

        public Functions GetFunctionByActionName(string actionName)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new
                    {
                        TargetFunctionID = 0,
                        TargetActionName = actionName
                    }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_Function_GetDetail] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_Function_GetDetail", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_Function_GetDetail] p_json_output: {jsonOutput}");
            var function = jsonOutput
                ?.StringToObject<CmsProcedureResult<CmsFunctionData>>()
                ?.Data;
            if (function == null)
            {
                return new Functions();
            }

            return new Functions
            {
                FunctionID = function.FunctionID,
                FunctionName = function.FunctionName,
                Url = function.Url,
                IsDisplay = function.IsDisplay,
                NewStatus = function.NewStatus,
                IsActive = function.IsActive,
                CreatedTime = function.CreatedTime,
                ParentID = function.ParentID,
                FatherName = string.IsNullOrWhiteSpace(function.ParentName)
                    ? function.FatherName
                    : function.ParentName,
                Order = function.OrderNo,
                CssIcon = function.CssIcon,
                Counter = function.Counter,
                IsReport = function.IsReport,
                ActionName = function.ActionName ?? string.Empty
            };
        }

        public List<Functions> GetListFunctionByUserID(int userID, int grant)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new
                    {
                        UserID = userID,
                        IsGrant = grant < 0 ? (int?)null : grant,
                        PageSize = 100000,
                        PageIndex = 1
                    }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_Function_GetList] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_Function_GetList", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_Function_GetList] p_json_output: {jsonOutput}");
            var functions = jsonOutput
                ?.StringToObject<CmsProcedureResult<List<CmsFunctionData>>>()
                ?.Data;
            return functions?.Select(function => new Functions
            {
                FunctionID = function.FunctionID,
                FunctionName = function.FunctionName,
                Url = function.Url,
                IsDisplay = function.IsDisplay,
                NewStatus = function.NewStatus,
                IsActive = function.IsActive,
                CreatedTime = function.CreatedTime,
                ParentID = function.ParentID,
                FatherName = function.FatherName,
                Order = function.OrderNo,
                CssIcon = function.CssIcon,
                Counter = function.Counter,
                IsReport = function.IsReport,
                ActionName = function.ActionName ?? string.Empty
            }).ToList() ?? new List<Functions>();
        }

        public int InsertUpdateFunction(Functions functions)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new { context, payload = functions }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_Function_Save] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_Function_Save", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_Function_Save] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }

        public int UpdateOrder(int functionID, int parentID, int order)
        {
            return UpdateOrder(new[]
            {
                new FunctionOrder
                {
                    FunctionID = functionID,
                    ParentID = parentID,
                    OrderNo = order
                }
            });
        }

        public int UpdateOrder(IReadOnlyCollection<FunctionOrder> functions)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new { context, payload = functions }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_Function_UpdateOrder] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_Function_UpdateOrder", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_Function_UpdateOrder] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }

        public int DelleteFunction(int functionID)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new { FunctionID = functionID }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_Function_Delete] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_Function_Delete", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_Function_Delete] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }

        public List<Functions> SelectAllFunctionID(int fatherID, string name, int isactive, int isdisplay)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new
                    {
                        ParentID = fatherID < 0 ? (int?)null : fatherID,
                        Keyword = name,
                        IsActive = isactive < 0 ? (int?)null : isactive,
                        IsDisplayOnly = isdisplay < 0 ? 0 : isdisplay,
                        PageSize = 100000,
                        PageIndex = 1
                    }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_Function_GetList] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_Function_GetList", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_Function_GetList] p_json_output: {jsonOutput}");
            var functions = jsonOutput
                ?.StringToObject<CmsProcedureResult<List<CmsFunctionData>>>()
                ?.Data;
            return functions?.Select(function => new Functions
            {
                FunctionID = function.FunctionID,
                FunctionName = function.FunctionName,
                Url = function.Url,
                IsDisplay = function.IsDisplay,
                NewStatus = function.NewStatus,
                IsActive = function.IsActive,
                CreatedTime = function.CreatedTime,
                ParentID = function.ParentID,
                FatherName = function.FatherName,
                Order = function.OrderNo,
                CssIcon = function.CssIcon,
                Counter = function.Counter,
                IsReport = function.IsReport,
                ActionName = function.ActionName ?? string.Empty
            }).ToList() ?? new List<Functions>();
        }
    }
}
