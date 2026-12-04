using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using MySqlConnector;

namespace DataAccess.Ticket.DAOImpl
{
    public class SponsorDAOImpl : ISponsorDAO
    {
        private readonly IMySQLHelper dbHelper;

        public SponsorDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            dbHelper = dBHelperFactory.GetOrAddDBHelper(
                "Ticket",
                ConnectionString.ResolveLocal("Ticket"));
        }

        public GetSponsorListResponse GetSponsorList(GetSponsorListRequest requestData)
        {
            var response = new GetSponsorListResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Status", DbValue(requestData.Status))
                .AddInput("p_PageIndex", requestData.PageIndex)
                .AddInput("p_PageSize", requestData.PageSize)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .Build();

            response.Sponsors = dbHelper.GetListSP<SponsorDto>("CMS_SP_Sponsor_GetList", pars) ?? new List<SponsorDto>();
            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = 1;
            response.ResponseMessage = string.Empty;
            return response;
        }

        public GetSponsorByIdResponse GetSponsorById(GetSponsorByIdRequest requestData)
        {
            var response = new GetSponsorByIdResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_SponsorID", requestData.SponsorID)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .Build();

            response.SponsorInfo = dbHelper.GetInstanceSP<SponsorDto>("CMS_SP_Sponsor_GetByID", pars);
            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = 1;
            response.ResponseMessage = string.Empty;
            return response;
        }

        public InsertSponsorResponse InsertSponsor(InsertSponsorRequest requestData)
        {
            var response = new InsertSponsorResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_SponsorName", requestData.SponsorName)
                .AddInput("p_LogoUrl", DbValue(requestData.LogoUrl))
                .AddInput("p_DisplayOrder", requestData.DisplayOrder)
                .AddInput("p_CreatedBy", requestData.CreatedBy)
                .AddOutput("p_NewSponsorID", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Sponsor_Insert", pars);
            response.NewSponsorID = pars.GetValue<int>("p_NewSponsorID");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public BaseActionResponse UpdateSponsor(UpdateSponsorRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_SponsorID", requestData.SponsorID)
                .AddInput("p_SponsorName", DbValue(requestData.SponsorName))
                .AddInput("p_LogoUrl", DbValue(requestData.LogoUrl))
                .AddInput("p_DisplayOrder", requestData.DisplayOrder)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Sponsor_Update", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public BaseActionResponse DeleteSponsor(DeleteSponsorRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_SponsorID", requestData.SponsorID)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Sponsor_Delete", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        private static object DbValue(object? value)
        {
            return value ?? DBNull.Value;
        }
    }
}
