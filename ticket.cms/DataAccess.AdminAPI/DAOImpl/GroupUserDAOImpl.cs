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
    public class GroupUserDAOImpl : IGroupUserDAO
    {
        private readonly IMySQLHelper dBCMS_Admin;
        private readonly object context;

        public GroupUserDAOImpl(IMySQLHelperFactory mySQLHelperFactory, IHttpContextAccessor httpContextAccessor)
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

        public int Delete(int groupID)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new { GroupID = groupID }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_GroupUser_Delete] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_GroupUser_Delete", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_GroupUser_Delete] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }

        public List<GroupUser> GetList(string keyword, int pageSize, int pageIndex)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
                    payload = new
                    {
                        Keyword = keyword,
                        PageSize = pageSize,
                        PageIndex = pageIndex
                    }
                }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_GroupUser_GetList] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_GroupUser_GetList", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_GroupUser_GetList] p_json_output: {jsonOutput}");
            var groupPage = jsonOutput
                ?.StringToObject<CmsProcedureResult<CmsPagedData<CmsGroupUserData>>>()
                ?.Data;
            var groups = groupPage?.Items;
            return groups?.Select(group => new GroupUser
            {
                GroupID = group.GroupID,
                GroupName = group.GroupName,
                Status = group.Status,
                CreatedTime = group.CreatedTime,
                Counter = group.Counter > 0 ? group.Counter : groupPage?.TotalRecords ?? 0
            }).ToList() ?? new List<GroupUser>();
        }

        public int Save(GroupUser group)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new { context, payload = group }))
                .AddOutput("p_json_output", MySqlDbType.JSON)
                .Build();

            NLogLogger.LogInfo($"[CMS_SP_GroupUser_Save] p_json_input: {pars.GetValue<string>("p_json_input")}");
            dBCMS_Admin.ExecuteNonQuerySP("CMS_SP_GroupUser_Save", pars);
            var jsonOutput = pars.GetValue<string>("p_json_output");
            NLogLogger.LogInfo($"[CMS_SP_GroupUser_Save] p_json_output: {jsonOutput}");
            var result = jsonOutput
                ?.StringToObject<CmsProcedureResult<object>>();
            return result?.ResponseCode ?? -99;
        }
    }
}
