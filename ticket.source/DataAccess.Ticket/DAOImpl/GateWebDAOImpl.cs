using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Extentions;
using Microsoft.AspNetCore.Http;
using MySqlConnector;
using MySQLHelpers;
using Newtonsoft.Json.Linq;
using System.Data;
using System.Diagnostics;

namespace DataAccess.Ticket.DAOImpl;

public class GateWebDAOImpl : IGateWebDAO
{
    private readonly IMySQLHelper dBHelper;
    private readonly IMySQLHelper dBCMS_Admin;

    public GateWebDAOImpl(IMySQLHelperFactory dBHelperFactory)
    {
        this.dBHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        this.dBCMS_Admin = dBHelperFactory.GetOrAddDBHelper("CMS_Admin", ConnectionString.CMS_Admin);
    }
    #region Account CMS Login, check permission
    /// <summary>
    /// Xác thực người dùng
    /// </summary>
    /// <param name="username"></param>
    /// <param name="password"></param>
    /// <returns></returns>
    public int Authentication(string username, string password)
    {
        var context = new
        {
            Username = username,
            request_id = Activity.Current.TraceId.ToString()
        };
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
    /// Check quyền người dùng khi truy cập chức năng
    /// <param name="userID"></param>
    /// <param name="actionName"></param>
    /// <returns></returns>
    public UserFunction? CheckPermission(int userID, string actionName)
    {
        var context = new
        {
            UserID = userID,
            request_id = Activity.Current.TraceId.ToString()
        };
        var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_json_input", Config.Serializer(new
                {
                    context,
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
    /// <summary>
    /// Get User theo Username
    /// </summary>
    /// <param name="Username"></param>
    /// <returns></returns>
    public Users GetByUsername(string username)
    {
        var context = new
        {
            Username = username,
            request_id = Activity.Current.TraceId.ToString()
        };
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
    #endregion

    public GateWebLoginResponse GateWebLogin(GateWebLoginRequest requestData)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_UserID", requestData.UserID)
            .AddInput("p_UserName", requestData.UserName)
            .AddInput("p_GateCode", requestData.GateCode)
            .AddInput("p_ClientIP", requestData.ClientIP)
            .AddInput("p_TokenExpireHours", requestData.TokenExpireHours)

            .AddOutput("p_AccessToken", MySqlDbType.VarChar, 100)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();

        dBHelper.ExecuteNonQuerySP("SP_GateWeb_Login", pars);

        return new GateWebLoginResponse
        {
            AccessToken = pars.GetValue<string>("p_AccessToken") ?? "",
            ResponseCode = pars.GetValue<int>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
        };
    }
    public GateWebLogoutResponse GateWebLogout(string accessToken)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_AccessToken", accessToken)

            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();

        dBHelper.ExecuteNonQuerySP("SP_GateWeb_Logout", pars);

        return new GateWebLogoutResponse
        {
            ResponseCode = pars.GetValue<int>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
        };
    }
    public GateWebValidateTokenResponse GateWebValidateToken(GateWebValidateTokenRequest requestData)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_AccessToken", requestData.AccessToken)

            .AddOutput("p_UserID", MySqlDbType.Int32)
            .AddOutput("p_UserName", MySqlDbType.VarChar, 30)
            .AddOutput("p_GateCode", MySqlDbType.VarChar, 50)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();

        // Sử dụng ExecuteNonQuerySP vì Procedure chỉ trả ra các tham số OUTPUT
        dBHelper.ExecuteNonQuerySP("SP_GateWeb_ValidateToken", pars);

        return new GateWebValidateTokenResponse
        {
            UserID = pars.GetValue<int>("p_UserID"),
            UserName = pars.GetValue<string>("p_UserName") ?? "",
            GateCode = pars.GetValue<string>("p_GateCode") ?? "",
            ResponseCode = pars.GetValue<int>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
        };
    }
    public GateWebValidateTicketQRResponseDto GateWebValidateTicketQR(string qrCodeHash, int scheduleId)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_QRCodeHash", qrCodeHash)
            .AddInput("p_ScheduleId", scheduleId)

            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();

        // Lấy bản ghi đầu tiên từ Result Set
        var response = dBHelper.GetInstanceSP<GateWebValidateTicketQRResponseDto>("SP_GateWeb_ValidateTicketQR", pars);

        // Nếu không có bản ghi (ví dụ lỗi -1: không tồn tại), khởi tạo object mới để chứa code/msg
        if (response == null) response = new GateWebValidateTicketQRResponseDto();

        // Gán các giá trị từ Output Parameters vào Object trả về
        response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
        response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

        return response;
    }
    public GateWebConfirmCheckInResponse ConfirmTicketCheckIn(GateWebConfirmCheckInRequestData requestData)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_TicketID", requestData.TicketID)
            .AddInput("p_ScheduleId", requestData.ScheduleId)
            .AddInput("p_GateCode", requestData.GateCode)
            .AddInput("p_ScannedBy", requestData.ScannedBy)

            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();

        dBHelper.ExecuteNonQuerySP("SP_GateWeb_ConfirmTicketCheckIn", pars);

        return new GateWebConfirmCheckInResponse
        {
            ResponseCode = pars.GetValue<int>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
        };
    }
    public List<GateWebScheduleDto> GetActiveSchedules(string keyword)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_Keyword", string.IsNullOrEmpty(keyword) ? (object)DBNull.Value : keyword)
            .Build();
        var list = dBHelper.GetListSP<GateWebScheduleDto>("SP_GateWeb_GetActiveSchedules", pars);

        return list ?? new List<GateWebScheduleDto>();
    }
    public List<GateWebCheckInHistoryDto> GetCheckInHistory(int scheduleId, string keyword)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_ScheduleId", scheduleId)
            .AddInput("p_Keyword", string.IsNullOrEmpty(keyword) ? (object)DBNull.Value : keyword)
            .Build();

        // Lấy danh sách lịch sử từ Procedure
        var list = dBHelper.GetListSP<GateWebCheckInHistoryDto>("SP_GateWeb_GetCheckInHistory", pars);

        return list ?? new List<GateWebCheckInHistoryDto>();
    }
    public GateWebScheduleStatsResponse GetScheduleStats(int scheduleId)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_ScheduleId", scheduleId)

            .AddOutput("p_TotalTickets", MySqlDbType.Int32)
            .AddOutput("p_CheckedInCount", MySqlDbType.Int32)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();

        dBHelper.ExecuteNonQuerySP("SP_GateWeb_GetScheduleStats", pars);

        return new GateWebScheduleStatsResponse
        {
            TotalTickets = pars.GetValue<int>("p_TotalTickets"),
            CheckedInCount = pars.GetValue<int>("p_CheckedInCount"),
            ResponseCode = pars.GetValue<int>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
        };
    }
}
