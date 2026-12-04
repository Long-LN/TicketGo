using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using Lib.Utils.Enum;
using MySqlConnector;
using System.Collections;

namespace DataAccess.Ticket.DAOImpl
{
    public class BannerDAOImpl : IBannerDAO
    {
        private readonly IMySQLHelper dbHelper;

        public BannerDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            dbHelper = dBHelperFactory.GetOrAddDBHelper(
                "Ticket",
                ConnectionString.ResolveLocal("Ticket"));
        }

        public GetBannerListResponse GetBannerList(GetBannerListRequest requestData)
        {
            var response = new GetBannerListResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Keyword", DbValue(requestData.Keyword))
                .AddInput("p_CategoryCode", DbValue(requestData.CategoryCode))
                .AddInput("p_BannerType", DbValue(requestData.BannerType))
                .AddInput("p_Status", DbValue(requestData.Status))
                .AddInput("p_PageIndex", requestData.PageIndex)
                .AddInput("p_PageSize", requestData.PageSize)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .Build();

            response.Banners = dbHelper.GetListSP<BannerDto>("CMS_SP_Banner_GetList", pars) ?? new List<BannerDto>();
            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = EResponseCode.SUCCESS.Id;
            response.ResponseMessage = string.Empty;
            return response;
        }

        public GetBannerByIdResponse GetBannerById(GetBannerByIdRequest requestData)
        {
            var response = new GetBannerByIdResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_BannerID", requestData.BannerID)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .Build();

            response.BannerInfo = dbHelper.GetInstanceSP<BannerDetailDto>("CMS_SP_Banner_GetByID", pars);
            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = EResponseCode.SUCCESS.Id;
            response.ResponseMessage = string.Empty;
            return response;
        }

        public InsertBannerResponse InsertBanner(InsertBannerRequest requestData)
        {
            var response = new InsertBannerResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_CategoryCode", requestData.CategoryCode)
                .AddInput("p_BannerName", DbValue(requestData.BannerName))
                .AddInput("p_Title", DbValue(requestData.Title))
                .AddInput("p_Slogan", DbValue(requestData.Slogan))
                .AddInput("p_Description", DbValue(requestData.Description))
                .AddInput("p_ButtonText", DbValue(requestData.ButtonText))
                .AddInput("p_ButtonUrl", DbValue(requestData.ButtonUrl))
                .AddInput("p_BannerShape", DbValue(requestData.BannerShape))
                .AddInput("p_PatternImageUrl", DbValue(requestData.PatternImageUrl))
                .AddInput("p_BannerType", DbValue(requestData.BannerType))
                .AddInput("p_Position", DbValue(requestData.Position))
                .AddInput("p_ImageUrl", DbValue(requestData.ImageUrl))
                .AddInput("p_VideoUrl", DbValue(requestData.VideoUrl))
                .AddInput("p_CreatedBy", requestData.CreatedBy)
                .AddInput("p_RedirectUrl", DbValue(requestData.RedirectUrl))
                .AddOutput("p_NewBannerID", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Banner_Insert", pars);
            response.NewBannerID = pars.GetValue<int>("p_NewBannerID");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public BaseActionResponse UpdateBanner(UpdateBannerRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_BannerID", requestData.BannerID)
                .AddInput("p_BannerName", DbValue(requestData.BannerName))
                .AddInput("p_Title", DbValue(requestData.Title))
                .AddInput("p_Slogan", DbValue(requestData.Slogan))
                .AddInput("p_Description", DbValue(requestData.Description))
                .AddInput("p_ButtonText", DbValue(requestData.ButtonText))
                .AddInput("p_ButtonUrl", DbValue(requestData.ButtonUrl))
                .AddInput("p_BannerShape", DbValue(requestData.BannerShape))
                .AddInput("p_PatternImageUrl", DbValue(requestData.PatternImageUrl))
                .AddInput("p_BannerType", DbValue(requestData.BannerType))
                .AddInput("p_Position", DbValue(requestData.Position))
                .AddInput("p_ImageUrl", DbValue(requestData.ImageUrl))
                .AddInput("p_VideoUrl", DbValue(requestData.VideoUrl))
                .AddInput("p_RedirectUrl", DbValue(requestData.RedirectUrl))
                .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Banner_Update", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public BaseActionResponse DeleteBanner(DeleteBannerRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_BannerID", requestData.BannerID)
                .AddInput("p_DeletedBy", requestData.DeletedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Banner_Delete", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public BaseActionResponse ToggleBannerStatus(ToggleBannerStatusRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_BannerID", requestData.BannerID)
                .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Banner_ToggleStatus", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public BannerCategoryListResponse GetBannerCategories(string? keyword, string? status, int pageIndex, int pageSize)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Keyword", DbValue(keyword))
                .AddInput("p_Status", DbValue(status))
                .AddInput("p_PageIndex", pageIndex)
                .AddInput("p_PageSize", pageSize)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .Build();
            var sets = dbHelper.GetMultipleListsSP("CMS_SP_BannerCategory_GetList", pars,
                typeof(BannerCategoryDto), typeof(BannerCategoryThumbnailDto)) ?? new List<IList>();
            return new BannerCategoryListResponse
            {
                Categories = sets.Count > 0 ? sets[0].Cast<BannerCategoryDto>().ToList() : new(),
                TotalRecords = pars.GetValue<int>("p_TotalRecords")
            };
        }

        public BaseActionResponse ToggleBannerCategoryStatus(int categoryID, string updatedBy)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_CategoryID", categoryID)
                .AddInput("p_UpdatedBy", updatedBy)
                .AddOutput("p_NewStatus", MySqlDbType.VarChar, 10)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();
            dbHelper.ExecuteNonQuerySP("CMS_SP_BannerCategory_ToggleStatus", pars);
            return new BaseActionResponse
            {
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty
            };
        }

        public BaseActionResponse DeleteBannerCategory(int categoryID, string updatedBy)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_CategoryID", categoryID)
                .AddInput("p_UpdatedBy", updatedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();
            dbHelper.ExecuteNonQuerySP("CMS_SP_BannerCategory_Delete", pars);
            return new BaseActionResponse
            {
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty
            };
        }

        public BannerBatchSaveResponse BatchSaveBanners(string categoryCode, string? categoryStatus, string bannersJson, string updatedBy)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_CategoryCode", categoryCode)
                .AddInput("p_CategoryStatus", DbValue(categoryStatus))
                .AddInput("p_BannersJson", bannersJson)
                .AddInput("p_UpdatedBy", updatedBy)
                .AddOutput("p_SavedCount", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();
            dbHelper.ExecuteNonQuerySP("CMS_SP_Banner_BatchSave", pars);
            return new BannerBatchSaveResponse
            {
                SavedCount = pars.GetValue<int>("p_SavedCount"),
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty
            };
        }

        private static object DbValue(object? value)
        {
            return value ?? DBNull.Value;
        }
    }
}
