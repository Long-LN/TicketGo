using System;
using System.Linq;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Extentions;
using MySQLHelpers;
using MySqlConnector;
namespace DataAccess.Ticket.DAOImpl;

public class VenueDAOImpl : IVenueDAO
{
    private readonly IMySQLHelper db;
    public VenueDAOImpl(IMySQLHelperFactory factory)
    {
        db = factory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
    }

    public VenueResult GetList(VenueQuery request)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_Keyword", (object?)request.Keyword ?? DBNull.Value)
            .AddInput("p_Status", (object?)request.Status ?? DBNull.Value)
            .AddInput("p_FromDate", (object?)request.FromDate ?? DBNull.Value)
            .AddInput("p_ToDate", (object?)request.ToDate ?? DBNull.Value)
            .AddInput("p_PageIndex", request.PageIndex)
            .AddInput("p_PageSize", request.PageSize)
            .AddOutput("p_TotalRecords", MySqlDbType.Int32)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        var rows = db.GetListSP<VenueDto>("CMS_SP_Venue_GetList", pars);
        var result = ReadResult(pars);
        result.Venues = rows ?? new();
        if (result.ResponseCode == 1)
        {
            result.TotalRecords = pars.GetValue<int>("p_TotalRecords");
        }
        return result;
    }

    public VenueResult GetById(int venueID)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_VenueID", venueID)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        var sets = db.GetMultipleListsSP("CMS_SP_Venue_GetById", pars, typeof(VenueDto), typeof(VenueHallDto));
        var result = ReadResult(pars);
        result.Venues = sets?.Count > 0 ? sets[0].Cast<VenueDto>().ToList() : new();
        result.Halls = sets?.Count > 1 ? sets[1].Cast<VenueHallDto>().ToList() : new();
        return result;
    }

    public VenueResult GetDropdown()
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        var rows = db.GetListSP<VenueDto>("CMS_SP_Venue_GetDropdown", pars);
        var result = ReadResult(pars);
        result.Venues = rows ?? new();
        return result;
    }

    public VenueResult Save(VenueSaveData request)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_VenueID", request.VenueID)
            .AddInput("p_VenueName", request.VenueName)
            .AddInput("p_VenueAddr", request.VenueAddr)
            .AddInput("p_ProvinceId", DBNull.Value)
            .AddInput("p_Status", request.Status)
            .AddInput("p_Note", (object?)request.Note ?? DBNull.Value)
            .AddInput("p_UpdatedBy", (object?)request.UpdatedBy ?? DBNull.Value)
            .AddOutput("p_NewVenueID", MySqlDbType.Int32)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        db.ExecuteNonQuerySP("CMS_SP_Venue_Save", pars);
        var result = ReadResult(pars);
        if (result.ResponseCode == 1)
        {
            result.NewVenueID = pars.GetValue<int>("p_NewVenueID");
        }
        return result;
    }

    public VenueResult ChangeStatus(int venueID, string status, string? updatedBy)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_VenueID", venueID)
            .AddInput("p_NewStatus", status)
            .AddInput("p_UpdatedBy", (object?)updatedBy ?? DBNull.Value)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        db.ExecuteNonQuerySP("CMS_SP_Venue_ChangeStatus", pars);
        return ReadResult(pars);
    }

    public VenueResult Delete(int venueID, string? updatedBy)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_VenueID", venueID)
            .AddInput("p_UpdatedBy", (object?)updatedBy ?? DBNull.Value)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        db.ExecuteNonQuerySP("CMS_SP_Venue_Delete", pars);
        return ReadResult(pars);
    }

    private static VenueResult ReadResult(MySqlParameter[] pars)
    {
        return new()
        {
            ResponseCode = pars.GetValue<int>("p_ResponseCode"),
            ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
        };
    }
}
