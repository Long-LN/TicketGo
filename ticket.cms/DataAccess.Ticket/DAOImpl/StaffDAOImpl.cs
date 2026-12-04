using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using MySqlConnector;

namespace DataAccess.Ticket.DAOImpl
{
    public class StaffDAOImpl : IStaffDAO
    {
        private readonly IMySQLHelper dbHelper;

        public StaffDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            dbHelper = dBHelperFactory.GetOrAddDBHelper(
                "Ticket",
                ConnectionString.ResolveLocal("Ticket"));
        }

        public GetStaffListResponse GetStaffList(GetStaffListRequest requestData)
        {
            var response = new GetStaffListResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Keyword", DbValue(requestData.Keyword))
                .AddInput("p_Status", DbValue(requestData.Status))
                .AddInput("p_PageIndex", requestData.PageIndex)
                .AddInput("p_PageSize", requestData.PageSize)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            response.Staffs = dbHelper.GetListSP<StaffDto>("CMS_SP_Staff_GetList", pars) ?? new List<StaffDto>();
            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public GetStaffByIdResponse GetStaffById(GetStaffByIdRequest requestData)
        {
            var response = new GetStaffByIdResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_StaffID", requestData.StaffID)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            response.StaffInfo = dbHelper.GetInstanceSP<StaffDto>("CMS_SP_Staff_GetByID", pars);
            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public InsertStaffResponse InsertStaff(InsertStaffRequest requestData)
        {
            var response = new InsertStaffResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_FullName", requestData.FullName)
                .AddInput("p_Title", requestData.Title)
                .AddInput("p_DisplayOrder", requestData.DisplayOrder)
                .AddInput("p_AvatarUrl", DbValue(requestData.AvatarUrl))
                .AddInput("p_Description", DbValue(requestData.Description))
                .AddInput("p_CreatedBy", requestData.CreatedBy)
                .AddOutput("p_NewStaffID", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Staff_Insert", pars);
            response.NewStaffID = pars.GetValue<int>("p_NewStaffID");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public BaseActionResponse UpdateStaff(UpdateStaffRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_StaffID", requestData.StaffID)
                .AddInput("p_FullName", DbValue(requestData.FullName))
                .AddInput("p_Title", DbValue(requestData.Title))
                .AddInput("p_DisplayOrder", requestData.DisplayOrder)
                .AddInput("p_AvatarUrl", DbValue(requestData.AvatarUrl))
                .AddInput("p_Description", DbValue(requestData.Description))
                .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Staff_Update", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public BaseActionResponse DeleteStaff(DeleteStaffRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_StaffID", requestData.StaffID)
                .AddInput("p_DeletedBy", requestData.DeletedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Staff_Delete", pars);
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
