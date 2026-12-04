using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using MySqlConnector;

namespace DataAccess.Ticket.DAOImpl
{
    /// <summary>
    /// Gọi các SP CMS_SP_SitePartner_* trên DB Ticket để đọc, ghi đối tác tiêu biểu
    /// </summary>
    public class SitePartnerDAOImpl : ISitePartnerDAO
    {
        /// <summary>
        /// Kết nối tới DB nghiệp vụ Ticket
        /// </summary>
        private readonly IMySQLHelper dbHelper;

        /// <summary>
        /// Lấy kết nối DB Ticket từ factory dùng chung
        /// </summary>
        public SitePartnerDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            dbHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        }

        /// <summary>
        /// Lấy danh sách đối tác có phân trang, kèm tổng số bản ghi
        /// </summary>
        public GetSitePartnerListResponse GetSitePartnerList(GetSitePartnerListRequest requestData)
        {
            var response = new GetSitePartnerListResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Keyword", requestData.Keyword)
                .AddInput("p_Status", requestData.Status)
                .AddInput("p_PageIndex", requestData.PageIndex)
                .AddInput("p_PageSize", requestData.PageSize)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            response.SitePartners = dbHelper.GetListSP<SitePartnerDto>("CMS_SP_SitePartner_GetList", pars) ?? new List<SitePartnerDto>();
            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        /// <summary>
        /// Lấy một đối tác theo mã; không có thì SitePartnerInfo = null
        /// </summary>
        public GetSitePartnerByIdResponse GetSitePartnerById(GetSitePartnerByIdRequest requestData)
        {
            var response = new GetSitePartnerByIdResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_PartnerID", requestData.PartnerID)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            response.SitePartnerInfo = dbHelper.GetInstanceSP<SitePartnerDto>("CMS_SP_SitePartner_GetByID", pars);
            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        /// <summary>
        /// Thêm đối tác mới; SP chặn tên rỗng, logo rỗng, vị trí ngoài 1-100 hoặc trùng
        /// </summary>
        public InsertSitePartnerResponse InsertSitePartner(InsertSitePartnerRequest requestData)
        {
            var response = new InsertSitePartnerResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_PartnerName", requestData.PartnerName)
                .AddInput("p_LogoUrl", requestData.LogoUrl)
                .AddInput("p_WebsiteUrl", requestData.WebsiteUrl)
                .AddInput("p_DisplayOrder", requestData.DisplayOrder)
                .AddInput("p_CreatedBy", requestData.CreatedBy)
                .AddOutput("p_NewPartnerID", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_SitePartner_Insert", pars);
            response.NewPartnerID = pars.GetValue<int>("p_NewPartnerID");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        /// <summary>
        /// Sửa đối tác; SP chặn vị trí trùng và đối tác không tồn tại
        /// </summary>
        public BaseActionResponse UpdateSitePartner(UpdateSitePartnerRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_PartnerID", requestData.PartnerID)
                .AddInput("p_PartnerName", requestData.PartnerName)
                .AddInput("p_LogoUrl", requestData.LogoUrl)
                .AddInput("p_WebsiteUrl", requestData.WebsiteUrl)
                .AddInput("p_DisplayOrder", requestData.DisplayOrder)
                .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_SitePartner_Update", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        /// <summary>
        /// Xóa mềm đối tác; vị trí của đối tác được nhả ra cho bản ghi khác
        /// </summary>
        public BaseActionResponse DeleteSitePartner(DeleteSitePartnerRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_PartnerID", requestData.PartnerID)
                .AddInput("p_DeletedBy", requestData.DeletedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_SitePartner_Delete", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }
    }
}
