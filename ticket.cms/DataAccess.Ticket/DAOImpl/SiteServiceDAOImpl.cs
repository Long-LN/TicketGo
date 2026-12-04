using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using MySQLHelpers;
using MySqlConnector;
using System.Text.Json;

namespace DataAccess.Ticket.DAOImpl;

public sealed class SiteServiceDAOImpl : ISiteServiceDAO
{
    private readonly IMySQLHelper dbHelper;

    public SiteServiceDAOImpl(IMySQLHelperFactory dbHelperFactory)
    {
        dbHelper = dbHelperFactory.GetOrAddDBHelper(
            "Ticket", ConnectionString.ResolveLocal("Ticket"));
    }

    public SiteServiceListResult GetList(SiteServiceListRequest request)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_Keyword", DbValue(request.Keyword))
            .AddInput("p_ActionType", DbValue(request.ActionType))
            .AddInput("p_Status", DbValue(request.Status))
            .AddInput("p_PageIndex", request.PageIndex)
            .AddInput("p_PageSize", request.PageSize)
            .AddOutput("p_TotalRecords", MySqlDbType.Int32)
            .Build();
        var services = dbHelper.GetListSP<SiteServiceDto>("CMS_SP_SiteService_GetList", parameters)
            ?? new List<SiteServiceDto>();
        return new SiteServiceListResult
        {
            Services = services,
            TotalRecords = parameters.GetValue<int>("p_TotalRecords")
        };
    }

    public SiteServiceDto? GetById(int serviceId)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_ServiceId", serviceId)
            .AddOutput("p_TotalRecords", MySqlDbType.Int32)
            .Build();
        return dbHelper.GetInstanceSP<SiteServiceDto>("CMS_SP_SiteService_GetById", parameters);
    }

    public SiteServiceInsertResult Insert(SiteServiceSaveRequest request)
    {
        var parameters = SaveParameters(request, isInsert: true)
            .AddOutput("p_NewServiceId", MySqlDbType.Int32)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();
        dbHelper.ExecuteNonQuerySP("CMS_SP_SiteService_Insert", parameters);
        return new SiteServiceInsertResult
        {
            NewServiceId = parameters.GetValue<int>("p_NewServiceId"),
            ResponseCode = parameters.GetValue<int>("p_ResponseCode"),
            ResponseMessage = parameters.GetValue<string>("p_ResponseMessage") ?? string.Empty
        };
    }

    public BaseActionResponse Update(SiteServiceSaveRequest request)
    {
        var parameters = SaveParameters(request, isInsert: false)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();
        dbHelper.ExecuteNonQuerySP("CMS_SP_SiteService_Update", parameters);
        return ActionResult(parameters);
    }

    public BaseActionResponse Delete(int serviceId, string deletedBy)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_ServiceId", serviceId)
            .AddInput("p_DeletedBy", deletedBy)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();
        dbHelper.ExecuteNonQuerySP("CMS_SP_SiteService_Delete", parameters);
        return ActionResult(parameters);
    }

    public BaseActionResponse BatchReorder(IReadOnlyList<SiteServiceReorderRequest> items, string updatedBy)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_ServicesJson", JsonSerializer.Serialize(items))
            .AddInput("p_UpdatedBy", updatedBy)
            .AddOutput("p_UpdatedCount", MySqlDbType.Int32)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();
        dbHelper.ExecuteNonQuerySP("CMS_SP_SiteService_BatchReorder", parameters);
        return ActionResult(parameters);
    }

    private static List<MySqlParameter> SaveParameters(SiteServiceSaveRequest request, bool isInsert)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters();
        if (!isInsert)
        {
            parameters.AddInput("p_ServiceId", request.ServiceId);
        }
        return parameters
            .AddInput("p_Position", DbValue(request.Position))
            .AddInput("p_Icon", DbValue(request.Icon))
            .AddInput("p_Title", request.Title)
            .AddInput("p_Description", DbValue(request.Description))
            .AddInput("p_Content", DbValue(request.Content))
            .AddInput("p_DetailContent", DbValue(request.DetailContent))
            .AddInput("p_LinkCta", DbValue(request.LinkCta))
            .AddInput("p_Hotline", DbValue(request.Hotline))
            .AddInput("p_Zalo", DbValue(request.Zalo))
            .AddInput("p_HasRegister", request.HasRegister ? 1 : 0)
            .AddInput("p_ActionType", DbValue(request.ActionType))
            .AddInput(isInsert ? "p_CreatedBy" : "p_UpdatedBy", request.AuditUser);
    }

    private static BaseActionResponse ActionResult(MySqlParameter[] parameters)
    {
        return new BaseActionResponse
        {
            ResponseCode = parameters.GetValue<int>("p_ResponseCode"),
            ResponseMessage = parameters.GetValue<string>("p_ResponseMessage") ?? string.Empty
        };
    }

    private static object DbValue(object? value)
    {
        return value ?? DBNull.Value;
    }
}
