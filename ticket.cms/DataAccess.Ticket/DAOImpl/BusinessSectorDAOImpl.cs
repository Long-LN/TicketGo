using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using MySQLHelpers;
using MySqlConnector;

namespace DataAccess.Ticket.DAOImpl;

public sealed class BusinessSectorDAOImpl : IBusinessSectorDAO
{
    private readonly IMySQLHelper dbHelper;

    public BusinessSectorDAOImpl(IMySQLHelperFactory dbHelperFactory)
    {
        dbHelper = dbHelperFactory.GetOrAddDBHelper(
            "Ticket", ConnectionString.ResolveLocal("Ticket"));
    }

    public BusinessSectorListResult GetList(BusinessSectorListRequest request)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_Keyword", DbValue(request.Keyword))
            .AddInput("p_Status", DbValue(request.Status))
            .AddInput("p_PageIndex", request.PageIndex)
            .AddInput("p_PageSize", request.PageSize)
            .AddOutput("p_TotalRecords", MySqlDbType.Int32)
            .Build();
        var sectors = dbHelper.GetListSP<BusinessSectorDto>("CMS_SP_BusinessSector_GetList", parameters)
            ?? new List<BusinessSectorDto>();
        return new BusinessSectorListResult
        {
            Sectors = sectors,
            TotalRecords = parameters.GetValue<int>("p_TotalRecords")
        };
    }

    public BusinessSectorDto? GetById(int sectorId)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_SectorId", sectorId)
            .AddOutput("p_TotalRecords", MySqlDbType.Int32)
            .Build();
        return dbHelper.GetInstanceSP<BusinessSectorDto>("CMS_SP_BusinessSector_GetById", parameters);
    }

    public BusinessSectorInsertResult Insert(BusinessSectorSaveRequest request)
    {
        var parameters = SaveParameters(request, isInsert: true)
            .AddOutput("p_NewSectorId", MySqlDbType.Int32)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();
        dbHelper.ExecuteNonQuerySP("CMS_SP_BusinessSector_Insert", parameters);
        return new BusinessSectorInsertResult
        {
            NewSectorId = parameters.GetValue<int>("p_NewSectorId"),
            ResponseCode = parameters.GetValue<int>("p_ResponseCode"),
            ResponseMessage = parameters.GetValue<string>("p_ResponseMessage") ?? string.Empty
        };
    }

    public BaseActionResponse Update(BusinessSectorSaveRequest request)
    {
        var parameters = SaveParameters(request, isInsert: false)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();
        dbHelper.ExecuteNonQuerySP("CMS_SP_BusinessSector_Update", parameters);
        return ActionResult(parameters);
    }

    public BaseActionResponse Delete(int sectorId, string deletedBy)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_SectorId", sectorId)
            .AddInput("p_DeletedBy", deletedBy)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
            .Build();
        dbHelper.ExecuteNonQuerySP("CMS_SP_BusinessSector_Delete", parameters);
        return ActionResult(parameters);
    }

    private static List<MySqlParameter> SaveParameters(BusinessSectorSaveRequest request, bool isInsert)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters();
        if (!isInsert)
        {
            parameters.AddInput("p_SectorId", request.SectorId);
        }
        return parameters
            .AddInput("p_Position", DbValue(request.Position))
            .AddInput("p_Icon", DbValue(request.Icon))
            .AddInput("p_Title", request.Title)
            .AddInput("p_Description", DbValue(request.Description))
            .AddInput("p_LinkCta", DbValue(request.LinkCta))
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
