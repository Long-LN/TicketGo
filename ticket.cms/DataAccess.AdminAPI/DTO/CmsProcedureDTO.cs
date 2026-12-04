using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DataAccess.AdminAPI.DTO
{
    public sealed class CmsProcedureResult<T>
    {
        public string ErrorCode { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int ResponseCode { get; set; }
        public T? Data { get; set; }
        public string RawJson { get; set; } = string.Empty;
    }

    public sealed class CmsPagedData<T>
    {
        [JsonProperty("Items")]
        public List<T> Items { get; set; } = new();

        [JsonProperty("PageSize")]
        public int PageSize { get; set; }

        [JsonProperty("PageIndex")]
        public int PageIndex { get; set; }

        [JsonProperty("TotalRecords")]
        public int TotalRecords { get; set; }
    }

    public sealed class CmsUserDetailData
    {
        [JsonProperty("user_id")]
        public int UserID { get; set; }

        [JsonProperty("username")]
        public string Username { get; set; } = string.Empty;

        [JsonProperty("email")]
        public string Email { get; set; } = string.Empty;

        [JsonProperty("full_name")]
        public string FullName { get; set; } = string.Empty;

        [JsonProperty("password")]
        public string Password { get; set; } = string.Empty;

        [JsonProperty("is_administrator")]
        public bool IsAdministrator { get; set; }

        [JsonProperty("created_time")]
        public DateTime CreatedTime { get; set; }

        [JsonProperty("created_user")]
        public string CreatedUser { get; set; } = string.Empty;

        [JsonProperty("status")]
        public bool Status { get; set; }

        [JsonProperty("is_lock")]
        public bool IsLock { get; set; }
    }

    public sealed class CmsFunctionData
    {
        [JsonProperty("function_id")]
        public int FunctionID { get; set; }

        [JsonProperty("function_name")]
        public string FunctionName { get; set; } = string.Empty;

        [JsonProperty("url")]
        public string Url { get; set; } = string.Empty;

        [JsonProperty("is_display")]
        public bool IsDisplay { get; set; }

        [JsonProperty("new_status")]
        public bool NewStatus { get; set; }

        [JsonProperty("is_active")]
        public bool IsActive { get; set; }

        [JsonProperty("created_time")]
        public DateTime CreatedTime { get; set; }

        [JsonProperty("parent_id")]
        public int ParentID { get; set; }

        [JsonProperty("father_name")]
        public string FatherName { get; set; } = string.Empty;

        [JsonProperty("parent_name")]
        public string ParentName { get; set; } = string.Empty;

        [JsonProperty("order_no")]
        public int OrderNo { get; set; }

        [JsonProperty("css_icon")]
        public string CssIcon { get; set; } = string.Empty;

        [JsonProperty("counter")]
        public int Counter { get; set; }

        [JsonProperty("is_report")]
        public bool IsReport { get; set; }

        [JsonProperty("action_name")]
        public string? ActionName { get; set; }
    }

    public sealed class CmsGroupUserData
    {
        [JsonProperty("group_id")]
        public int GroupID { get; set; }

        [JsonProperty("group_name")]
        public string GroupName { get; set; } = string.Empty;

        [JsonProperty("status")]
        public bool Status { get; set; }

        [JsonProperty("created_time")]
        public DateTime CreatedTime { get; set; }

        [JsonProperty("counter")]
        public int Counter { get; set; }
    }

    public sealed class CmsUsersLogData
    {
        [JsonProperty("log_id")]
        public int LogID { get; set; }

        [JsonProperty("user_id")]
        public int UserID { get; set; }

        [JsonProperty("function_id")]
        public int FunctionID { get; set; }

        [JsonProperty("created_time")]
        public DateTime CreatedTime { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; } = string.Empty;

        [JsonProperty("log_type")]
        public int LogType { get; set; }

        [JsonProperty("full_name")]
        public string FullName { get; set; } = string.Empty;

        [JsonProperty("function_name")]
        public string FunctionName { get; set; } = string.Empty;

        [JsonProperty("client_ip")]
        public string ClientIP { get; set; } = string.Empty;

        [JsonProperty("username")]
        public string Username { get; set; } = string.Empty;
    }

    public sealed class CmsErrorLogData
    {
        [JsonProperty("id")]
        public int ID { get; set; }

        [JsonProperty("error_log_id")]
        public int ErrorLogID { get; set; }

        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonProperty("error_time")]
        public DateTime ErrorTime { get; set; }

        [JsonProperty("trace_id")]
        public string TraceID { get; set; } = string.Empty;

        [JsonProperty("sql_state")]
        public string SqlState { get; set; } = string.Empty;

        [JsonProperty("user_name")]
        public string UserName { get; set; } = string.Empty;

        [JsonProperty("host_name")]
        public string HostName { get; set; } = string.Empty;

        [JsonProperty("error_number")]
        public int ErrorNumber { get; set; }

        [JsonProperty("error_code")]
        public string? ErrorCode { get; set; }

        [JsonProperty("error_severity")]
        public int ErrorSeverity { get; set; }

        [JsonProperty("error_state")]
        public int ErrorState { get; set; }

        [JsonProperty("error_procedure")]
        public string ErrorProcedure { get; set; } = string.Empty;

        [JsonProperty("procedure_name")]
        public string ProcedureName { get; set; } = string.Empty;

        [JsonProperty("error_line")]
        public int ErrorLine { get; set; }

        [JsonProperty("error_message")]
        public string ErrorMessage { get; set; } = string.Empty;

        [JsonProperty("counter")]
        public int Counter { get; set; }

        [JsonProperty("input_payload")]
        public JToken? InputPayload { get; set; }
    }

    public sealed class CmsUserFunctionData
    {
        [JsonProperty("user_id")]
        public int UserID { get; set; }

        [JsonProperty("user_name")]
        public string UserName { get; set; } = string.Empty;

        [JsonProperty("username")]
        public string Username { get; set; } = string.Empty;

        [JsonProperty("function_id")]
        public int FunctionID { get; set; }

        [JsonProperty("function_name")]
        public string FunctionName { get; set; } = string.Empty;

        [JsonProperty("action_name")]
        public string ActionName { get; set; } = string.Empty;

        [JsonProperty("father_id")]
        public int FatherID { get; set; }

        [JsonProperty("father_name")]
        public string FatherName { get; set; } = string.Empty;

        [JsonProperty("is_grant")]
        public bool IsGrant { get; set; }

        [JsonProperty("is_allowed")]
        public bool IsAllowed { get; set; }

        [JsonProperty("is_insert")]
        public bool IsInsert { get; set; }

        [JsonProperty("is_update")]
        public bool IsUpdate { get; set; }

        [JsonProperty("is_delete")]
        public bool IsDelete { get; set; }

        [JsonProperty("is_read")]
        public bool IsRead { get; set; }

        [JsonProperty("is_assigned")]
        public bool IsAssigned { get; set; }

        [JsonProperty("created_user_id")]
        public int CreatedUserID { get; set; }
    }
}
