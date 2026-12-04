using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using MySqlConnector;

namespace DataAccess.Ticket.DAOImpl
{
    /// <summary>
    /// Gọi các SP CMS_SP_SiteCapability_* trên DB Ticket để đọc, ghi năng lực và chứng chỉ
    /// </summary>
    public class CapabilityDAOImpl : ICapabilityDAO
    {
        /// <summary>
        /// Kết nối tới DB nghiệp vụ Ticket
        /// </summary>
        private readonly IMySQLHelper dbHelper;

        /// <summary>
        /// Lấy kết nối DB Ticket từ factory dùng chung
        /// </summary>
        public CapabilityDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            dbHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        }

        /// <summary>
        /// Lấy danh sách năng lực có phân trang, kèm tổng số bản ghi
        /// </summary>
        public GetCapabilityListResponse GetCapabilityList(GetCapabilityListRequest requestData)
        {
            var response = new GetCapabilityListResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Keyword", requestData.Keyword)
                .AddInput("p_Status", requestData.Status)
                .AddInput("p_PageIndex", requestData.PageIndex)
                .AddInput("p_PageSize", requestData.PageSize)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .Build();

            response.Capabilities = dbHelper.GetListSP<CapabilityDto>("CMS_SP_SiteCapability_GetList", pars) ?? new List<CapabilityDto>();
            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = 1;
            response.ResponseMessage = string.Empty;
            return response;
        }

        /// <summary>
        /// Lấy một năng lực theo mã; không có thì CapabilityInfo = null
        /// </summary>
        public GetCapabilityByIdResponse GetCapabilityById(GetCapabilityByIdRequest requestData)
        {
            var response = new GetCapabilityByIdResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_CapabilityId", requestData.CapabilityID)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .Build();

            response.CapabilityInfo = dbHelper.GetInstanceSP<CapabilityDto>("CMS_SP_SiteCapability_GetById", pars);
            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = 1;
            response.ResponseMessage = string.Empty;
            return response;
        }

        /// <summary>
        /// Thêm năng lực mới; SP chặn tiêu đề rỗng, vị trí ngoài 1-10 hoặc trùng
        /// </summary>
        public InsertCapabilityResponse InsertCapability(InsertCapabilityRequest requestData)
        {
            var response = new InsertCapabilityResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Position", requestData.Position)
                .AddInput("p_Icon", requestData.Icon)
                .AddInput("p_Title", requestData.Title)
                .AddInput("p_Description", requestData.Description)
                .AddInput("p_LinkCta", requestData.LinkCta)
                .AddInput("p_CreatedBy", requestData.CreatedBy)
                .AddOutput("p_NewCapabilityId", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_SiteCapability_Insert", pars);
            response.NewCapabilityID = pars.GetValue<int>("p_NewCapabilityId");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        /// <summary>
        /// Sửa năng lực; SP chặn vị trí trùng và năng lực không tồn tại
        /// </summary>
        public BaseActionResponse UpdateCapability(UpdateCapabilityRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_CapabilityId", requestData.CapabilityID)
                .AddInput("p_Position", requestData.Position)
                .AddInput("p_Icon", requestData.Icon)
                .AddInput("p_Title", requestData.Title)
                .AddInput("p_Description", requestData.Description)
                .AddInput("p_LinkCta", requestData.LinkCta)
                .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_SiteCapability_Update", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        /// <summary>
        /// Xóa mềm năng lực; vị trí của năng lực được nhả ra cho bản ghi khác
        /// </summary>
        public BaseActionResponse DeleteCapability(DeleteCapabilityRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_CapabilityId", requestData.CapabilityID)
                .AddInput("p_DeletedBy", requestData.DeletedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_SiteCapability_Delete", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }
    }
}
