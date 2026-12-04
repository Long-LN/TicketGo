using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Lib.Utils.Extentions;
using System;
using System.Collections.Generic;
using MySqlConnector;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccess.Ticket.DAOImpl
{
    public class ShowDAOImpl : IShowDAO
    {
        private readonly IMySQLHelper dbHelper;

        public ShowDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            this.dbHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        }

        public BaseActionResponse AssignCategories(ShowCategoryRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", requestData.ShowID)
                .AddInput("p_CategoryIdsJson", requestData.CategoryIdsJson)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Show_AssignCategories", pars);

            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }

        public BaseActionResponse ChangeStatus(ChangeShowStatusRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", requestData.ShowID)
                .AddInput("p_Status", requestData.Status)
                .AddInput("p_ModifiedBy", requestData.ModifiedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Show_ChangeStatus", pars);

            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }

        public BaseActionResponse DeleteShow(DeleteShowRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", requestData.ShowID)
                .AddInput("p_ModifiedBy", requestData.ModifiedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Show_Delete", pars);

            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }

        public GetShowByIdResponse GetShowById(GetShowByIdRequest requestData)
        {
            var response = new GetShowByIdResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", requestData.ShowID)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            response.ShowInfo = dbHelper.GetInstanceSP<ShowDto>("CMS_SP_Show_GetById", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }

        public GetShowCategoriesResponse GetShowCategories(GetShowCategoriesRequest requestData)
        {
            var response = new GetShowCategoriesResponse();
            var parameterBuilder = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", requestData.ShowID)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32);
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                parameterBuilder.AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200);
            }
            var pars = parameterBuilder.Build();

            response.Categories = dbHelper.GetListSP<ShowCategoryDto>("CMS_SP_Show_GetCategories", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            return response;
        }

        public GetShowListResponse GetShowList(GetShowListRequest requestData)
        {
            var response = new GetShowListResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Keyword", requestData.Keyword)
                .AddInput("p_ShowType", (object?)requestData.ShowType ?? DBNull.Value)
                .AddInput("p_TargetAudience", (object?)requestData.TargetAudience ?? DBNull.Value)
                .AddInput("p_CategoryId", (object?)requestData.CategoryId ?? DBNull.Value)
                .AddInput("p_Status", requestData.Status)
                .AddInput("p_FromDate", (object?)requestData.FromDate ?? DBNull.Value)
                .AddInput("p_ToDate", (object?)requestData.ToDate ?? DBNull.Value)
                .AddInput("p_PageIndex", requestData.PageIndex)
                .AddInput("p_PageSize", requestData.PageSize)
                .AddInput("p_ReturnResultSet", 1)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            response.Shows = dbHelper.GetListSP<ShowGenaralDto>("CMS_SP_Show_GetList", pars);

            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }

        public InsertShowResponse InsertShow(InsertShowRequest requestData)
        {
            // TEMPORARY_SP_COMPATIBILITY_RESIDUE: deployed signature still includes p_Duration.
            // NULL is accepted; Show has no Duration business input.
            var response = new InsertShowResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowCode", (object?)requestData.ShowCode ?? DBNull.Value)
                .AddInput("p_ShowName", requestData.ShowName)
                .AddInput("p_SubTitle", (object?)requestData.SubTitle ?? DBNull.Value)
                .AddInput("p_ShowType", (object?)requestData.ShowType ?? DBNull.Value)
                .AddInput("p_TargetAudience", (object?)requestData.TargetAudience ?? DBNull.Value)
                .AddInput("p_Producer", (object?)requestData.Producer ?? DBNull.Value)
                .AddInput("p_SuitableVenue", (object?)requestData.SuitableVenue ?? DBNull.Value)
                .AddInput("p_WorkOrigin", (object?)requestData.WorkOrigin ?? DBNull.Value)
                .AddInput("p_ShortDescription", requestData.ShortDescription)
                .AddInput("p_Description", requestData.Description)
                .AddInput("p_CoreValuesJson", (object?)requestData.CoreValuesJson ?? DBNull.Value)
                .AddInput("p_RolesJson", (object?)requestData.RolesJson ?? DBNull.Value)
                .AddInput("p_Status", requestData.Status)
                .AddInput("p_Director", requestData.Director)
                .AddInput("p_Performers", requestData.Performers)
                .AddInput("p_AvatarUrl", requestData.AvatarUrl)
                .AddInput("p_PosterUrl", requestData.PosterUrl)
                .AddInput("p_TrailerUrl", requestData.TrailerUrl)
                .AddInput("p_Duration", DBNull.Value)
                .AddInput("p_CategoryIdsJson", requestData.CategoryIdsJson)
                .AddInput("p_GalleryUrlsJson", requestData.GalleryUrlsJson.ObjectToString())
                .AddInput("p_CreatedBy", requestData.CreatedBy)
                .AddOutput("p_NewShowID", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Show_Insert", pars);

            response.NewShowID = pars.GetValue<int>("p_NewShowID");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }

        public BaseActionResponse UpdateShow(UpdateShowRequest requestData)
        {
            // TEMPORARY_SP_COMPATIBILITY_RESIDUE: retain the deployed p_Duration slot with truthful NULL.
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", requestData.ShowID)
                .AddInput("p_ShowCode", (object?)requestData.ShowCode ?? DBNull.Value)
                .AddInput("p_ShowName", requestData.ShowName)
                .AddInput("p_SubTitle", (object?)requestData.SubTitle ?? DBNull.Value)
                .AddInput("p_ShowType", (object?)requestData.ShowType ?? DBNull.Value)
                .AddInput("p_TargetAudience", (object?)requestData.TargetAudience ?? DBNull.Value)
                .AddInput("p_Producer", (object?)requestData.Producer ?? DBNull.Value)
                .AddInput("p_SuitableVenue", (object?)requestData.SuitableVenue ?? DBNull.Value)
                .AddInput("p_WorkOrigin", (object?)requestData.WorkOrigin ?? DBNull.Value)
                .AddInput("p_ShortDescription", requestData.ShortDescription)
                .AddInput("p_Description", requestData.Description)
                .AddInput("p_CoreValuesJson", (object?)requestData.CoreValuesJson ?? DBNull.Value)
                .AddInput("p_RolesJson", (object?)requestData.RolesJson ?? DBNull.Value)
                .AddInput("p_Director", requestData.Director)
                .AddInput("p_Performers", requestData.Performers)
                .AddInput("p_AvatarUrl", requestData.AvatarUrl)
                .AddInput("p_PosterUrl", requestData.PosterUrl)
                .AddInput("p_TrailerUrl", requestData.TrailerUrl)
                .AddInput("p_Duration", DBNull.Value)
                .AddInput("p_CategoryIdsJson", requestData.CategoryIdsJson)
                .AddInput("p_GalleryUrlsJson", requestData.GalleryUrlsJson == null ? DBNull.Value : (object)requestData.GalleryUrlsJson.ObjectToString())
                .AddInput("p_ModifiedBy", requestData.ModifiedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Show_Update", pars);

            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }

        public BaseActionResponse RemoveCategories(ShowCategoryRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", requestData.ShowID)
                .AddInput("p_CategoryIdsJson", requestData.CategoryIdsJson)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Show_RemoveCategories", pars);

            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }

        public BaseActionResponse ReplaceCategories(ShowCategoryRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", requestData.ShowID)
                .AddInput("p_CategoryIdsJson", requestData.CategoryIdsJson)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Show_ReplaceCategories", pars);

            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }


    }
}
