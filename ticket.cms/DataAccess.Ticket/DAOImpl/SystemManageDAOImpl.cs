using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using MySqlConnector;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Net.NetworkInformation;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace DataAccess.Ticket.DAOImpl
{
    public class SystemManageDAOImpl : ISystemManageDAO
    {
        private readonly IMySQLHelper dbHelper;

        public SystemManageDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            this.dbHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        }


        #region Sơ đồ rạp
        public BaseActionResponse Hall_UpdateMetadataLocal(int hallId, string hallName, string? note, string? updatedBy)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_HallId", hallId)
                .AddInput("p_HallName", hallName)
                .AddInput("p_Note", (object?)note ?? DBNull.Value)
                .AddInput("p_UpdatedBy", (object?)updatedBy ?? DBNull.Value)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
            dbHelper.ExecuteNonQuerySP("Local_SP_Hall_UpdateMetadata", pars);
            return new BaseActionResponse
            {
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
            };
        }

        /// <summary>
        /// Danh sách sơ đồ rạp
        /// </summary>
        /// <returns></returns>
        public List<HallManage> HallManage_GetList(string keyword, int venueId, string status, DateTime? fromDate, DateTime? toDate, int pageIndex, int pageSize, string logID, out int totalRecord, out int code, out string message)
        {
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_Keyword", keyword)
                    .AddInput("p_VenueId", venueId)
                    .AddInput("p_Status", status)
                    .AddInput("p_FromDate", (object?)fromDate ?? DBNull.Value)
                    .AddInput("p_ToDate", (object?)toDate ?? DBNull.Value)
                    .AddInput("p_PageIndex", pageIndex)
                    .AddInput("p_PageSize", pageSize)
                    .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();
                var result = dbHelper.GetListSP<HallManage>("CMS_SP_Hall_GetList", pars);

                totalRecord = pars.GetValue<int>("p_TotalRecords");
                code = pars.GetValue<int>("p_ResponseCode");
                message = pars.GetValue<string>("p_ResponseMessage") ?? "";

                return result;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);

                totalRecord = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                code = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                message = EResponseCode.EXCEPTION_DATABASE_CONNECT.Description;

                return new List<HallManage>();
            }
        }

        /// <summary>
        /// Thông tin sơ đồ rạp
        /// </summary>
        /// <returns></returns>
        public HallManageDetail? HallManage_GetById(int hallId, string logID, out int code, out string message)
        {
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_HallId", hallId)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();

                var result = dbHelper.GetInstanceSP<HallManageDetail>("CMS_SP_Hall_GetById", pars);
                code = pars.GetValue<int>("p_ResponseCode");
                message = pars.GetValue<string>("p_ResponseMessage") ?? "";
                return result;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                code = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                message = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
                return null;
            }
        }

        /// <summary>
        /// Lưu thông tin rạp và cấu hình loại ghế cho Create/Edit.
        /// </summary>
        public BaseActionResponse Hall_Save_Wizard(HallSaveWizard_DbReq requestData, string logID, out int newHallId)
        {
            var response = new BaseActionResponse();
            newHallId = 0;
            try
            {
                var pars = new MySqlParameter[]
                {
                    new MySqlParameter("p_HallId", MySqlDbType.Int32) { Value = requestData.HallId },
                    new MySqlParameter("p_VenueId", MySqlDbType.Int32) { Value = requestData.VenueId },
                    new MySqlParameter("p_HallName", MySqlDbType.VarChar, 200) { Value = requestData.HallName },
                    new MySqlParameter("p_Capacity", MySqlDbType.Int32) { Value = requestData.Capacity },
                    new MySqlParameter("p_Scale", MySqlDbType.VarChar, 100) { Value = (object?)requestData.Scale ?? DBNull.Value },
                    new MySqlParameter("p_BackgroundImageUrl", MySqlDbType.VarChar, 500) { Value = (object?)requestData.BackgroundImageUrl ?? DBNull.Value },
                    new MySqlParameter("p_Note", MySqlDbType.VarChar, 500) { Value = (object?)requestData.Note ?? DBNull.Value },
                    new MySqlParameter("p_Status", MySqlDbType.VarChar, 20) { Value = requestData.Status },
                    new MySqlParameter("p_SeatTypesJson", MySqlDbType.LongText) { Value = requestData.SeatTypesJson },
                    new MySqlParameter("p_UpdatedBy", MySqlDbType.VarChar, 50) { Value = requestData.UpdatedBy }
                }.AddOutput("p_NewHallId", MySqlDbType.Int32)
                 .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                 .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255);
                dbHelper.ExecuteNonQuerySP("CMS_SP_Hall_Save_Wizard", pars);
                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
                if (response.ResponseCode > 0)
                {
                    var hallIdValue = pars.First(p => p.ParameterName == "p_NewHallId").Value;
                    if (hallIdValue != null && hallIdValue != DBNull.Value)
                    {
                        newHallId = Convert.ToInt32(hallIdValue);
                    }
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
            }
            return response;
        }

        public BaseActionResponse Hall_Save_Atomic(HallSaveWizard_DbReq requestData, string logID, out int newHallId)
        {
            var response = new BaseActionResponse();
            newHallId = 0;
            try
            {
                var parameters = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_Input", JsonConvert.SerializeObject(requestData))
                    .AddOutput("p_NewHallId", MySqlDbType.Int32)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();
                dbHelper.ExecuteNonQuerySP("Local_SP_Hall_SaveAtomic", parameters);
                response.ResponseCode = parameters.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = parameters.GetValue<string>("p_ResponseMessage") ?? string.Empty;
                if (response.ResponseCode > 0)
                {
                    newHallId = parameters.GetValue<int>("p_NewHallId");
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
            }
            return response;
        }

        public BaseActionResponse Hall_GetSavedRequest(string actor, string saveKey, string logID)
        {
            var response = new BaseActionResponse();
            try
            {
                var parameters = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_Actor", actor)
                    .AddInput("p_SaveKey", saveKey)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .Build();
                dbHelper.ExecuteNonQuerySP("Local_SP_Hall_GetSavedRequest", parameters);
                response.ResponseCode = parameters.GetValue<int>("p_ResponseCode");
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
            }
            return response;
        }

        /// <summary>
        /// Thêm sơ đồ rạp theo hợp đồng legacy.
        /// </summary>
        public BaseActionResponse HallManage_Insert(HallManageInsert_DbReq requestData, string logID, out int newHallID)
        {
            var response = new BaseActionResponse();

            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_HallName", requestData.HallName)
                    .AddInput("p_Note", requestData.Note)
                    .AddInput("p_SeatTypesJson", requestData.SeatTypesJson)
                    .AddInput("p_VenueId", requestData.VenueId)
                    .AddInput("p_CreatedBy", requestData.CreatedBy)
                    .AddOutput("p_NewHallId", MySqlDbType.Int32)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();

                dbHelper.ExecuteNonQuerySP("CMS_SP_Hall_Insert", pars);

                newHallID = pars.GetValue<int>("p_NewHallId");
                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                newHallID = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
            }
            
            return response;
        }

        /// <summary>
        /// Import ghế cho sơ đồ rạp
        /// </summary>
        public BaseActionResponse Hall_ImportSeatMap(HallImportSeatMap_DbReq requestData, string logID)
        {
            var response = new BaseActionResponse();
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_HallId", requestData.HallId)
                    .AddInput("p_TempHallId", (object?)requestData.TempHallId ?? DBNull.Value)
                    .AddInput("p_SeatsJson", requestData.SeatsJson)
                    .AddInput("p_Mode", requestData.Mode ?? "SAVE")
                    .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                    .Build();

                dbHelper.ExecuteNonQuerySP("CMS_SP_Hall_ImportSeatMap", pars);

                response.ResponseCode = Convert.ToInt32(pars.GetValue<long>("p_ResponseCode"));
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
            }
            
            return response;
        }

        /// <summary>
        /// Sửa sơ đồ rạp
        /// </summary>
        public BaseActionResponse HallManage_Update(HallManageUpdate_DbReq requestData, string logID)
        {
            var response = new BaseActionResponse();
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_HallId", requestData.HallId)
                .AddInput("p_HallName", requestData.HallName)
                .AddInput("p_Note", requestData.Note)
                .AddInput("p_SeatTypesJson", requestData.SeatTypesJson)
                .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                .Build();

                dbHelper.ExecuteNonQuerySP("CMS_SP_Hall_Update", pars);

                response.ResponseCode = Convert.ToInt32(pars.GetValue<long>("p_ResponseCode"));
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
            }

            return response;
        }

        /// <summary>
        /// Đổ tọa độ và kích thước từ Tool vẽ Sơ đồ (Canvas/SVG JSON) vào Database.
        /// </summary>
        public BaseActionResponse Hall_UpdateSeatCoordinates(HallUpdateSeatCoordinates_DbReq requestData, string logID)
        {
            var response = new BaseActionResponse();

            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_HallId", requestData.HallId)
                    .AddInput("p_CoordinatesJson", requestData.CoordinatesJson)
                    .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();

                dbHelper.ExecuteNonQuerySP("CMS_SP_Hall_UpdateSeatCoordinates", pars);

                response.ResponseCode = pars.GetValue<int?>("p_ResponseCode") ?? -1;
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            }
            catch (Exception ex)
            {
                // Log exception if needed
                NLogLogger.PublishException(ex, logID);

                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
            }

            return response;
        }

        /// <summary>
        /// Đóng hoặc Mở rạp diễn thủ công
        /// </summary>
        public BaseActionResponse HallManage_ChangeStatus(HallManageChangeStatus_DbReq requestData, string logID)
        {
            var response = new BaseActionResponse();

            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_HallId", requestData.HallId)
                    .AddInput("p_Action", requestData.Action)
                    .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();

                dbHelper.ExecuteNonQuerySP("CMS_SP_Hall_ChangeStatus", pars);

                response.ResponseCode = pars.GetValue<int?>("p_ResponseCode") ?? -1;
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);

                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
            }

            return response;
        }

        /// <summary>
        /// Xóa rạp
        /// </summary>
        public BaseActionResponse HallManage_Delete(HallManageDelete_DbReq requestData, string logID)
        {
            var response = new BaseActionResponse();

            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_HallId", requestData.HallId)
                    .AddInput("p_DeletedBy", requestData.DeletedBy)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();

                dbHelper.ExecuteNonQuerySP("CMS_SP_Hall_Delete", pars);

                response.ResponseCode = pars.GetValue<int?>("p_ResponseCode") ?? -1;
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);

                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
            }

            return response;
        }

        /// <summary>
        /// Danh sách sơ đồ rạp theo ID
        /// </summary>
        /// <returns></returns>
        public List<SeatMapView> Hall_GetSeatMap(int hallId, string logID, out int code, out string message)
        {
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_HallId", hallId)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();
                var result = dbHelper.GetListSP<SeatMapView>("CMS_SP_Hall_GetSeatMap", pars);

                code = pars.GetValue<int>("p_ResponseCode");
                message = pars.GetValue<string>("p_ResponseMessage") ?? "";

                return result;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                code = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                message = EResponseCode.EXCEPTION_DATABASE_CONNECT.Description;

                return new List<SeatMapView>();
            }
        }

        /// <summary>
        /// Danh sách loại ghế theo rạp
        /// </summary>
        /// <returns></returns>
        public List<HallSeatType> HallSeatType_GetByHall(int hallID, string logID, out int code, out string message)
        {
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_HallId", hallID)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();
                var result = dbHelper.GetListSP<HallSeatType>("CMS_SP_HallSeatType_GetByHall", pars);

                code = pars.GetValue<int>("p_ResponseCode");
                message = pars.GetValue<string>("p_ResponseMessage") ?? "";

                return result;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);

                code = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                message = EResponseCode.EXCEPTION_DATABASE_CONNECT.Description;

                return new List<HallSeatType>();
            }
        }
        #endregion

        #region Quản lý tin tức
        /// <summary>
        /// Danh sách chuyên mục và tin tức
        /// </summary>
        /// <returns></returns>
        public List<NewsManage> News_GetTree(string keyword, string status, int pageIndex, int pageSize, string logID, out int totalRecord)
        {
            try
            {
                if (Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") == true)
                {
                    var localParameters = MySqlParameterExtention.CreateMySqlParameters()
                        .AddInput("p_Keyword", keyword)
                        .AddInput("p_Status", status)
                        .AddInput("p_PageIndex", pageIndex)
                        .AddInput("p_PageSize", pageSize)
                        .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                        .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                        .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                        .Build();
                    var rows = dbHelper.GetListSP<NewsManage>("CMS_SP_News_GetTree", localParameters);
                    totalRecord = localParameters.GetValue<int>("p_TotalRecords");
                    if (localParameters.GetValue<int>("p_ResponseCode") != 1)
                    {
                        totalRecord = -1;
                        return new List<NewsManage>();
                    }
                    return rows ?? new List<NewsManage>();
                }
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_Keyword", keyword)
                    .AddInput("p_Status", status)
                    .AddInput("p_PageIndex", pageIndex)
                    .AddInput("p_PageSize", pageSize)
                    .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                    .Build();

                // 1. Khai báo các kiểu dữ liệu tương ứng với RS1 và RS2 trong Store
                // Giả sử NewsManage có đủ các trường của cả Category và Article
                Type[] targetTypes = new Type[] { typeof(NewsManage), typeof(NewsManage) };

                // 2. Gọi hàm lấy nhiều danh sách
                List<IList> multipleResults = dbHelper.GetMultipleListsSP("CMS_SP_News_GetTree", pars, targetTypes);

                totalRecord = pars.GetValue<int>("p_TotalRecords");

                var finalResult = new List<NewsManage>();

                if (multipleResults != null && multipleResults.Count >= 2)
                {
                    // Ép kiểu về List<NewsManage> cho từng bảng
                    var categories = (List<NewsManage>)multipleResults[0];
                    var articles = (List<NewsManage>)multipleResults[1];

                    // 3. Logic gộp Cha (Chuyên mục) và Con (Bài viết)
                    foreach (var cat in categories)
                    {
                        // Đánh dấu đây là dòng Cha
                        cat.IsParent = true;
                        cat.ParentID = 0;
                        cat.UniqueKey = "CAT_" + cat.CategoryID; // UniqueKey cho TableRenderer.js
                        finalResult.Add(cat);

                        // Tìm các bài viết thuộc chuyên mục này
                        var childs = articles.Where(x => x.CategoryID == cat.CategoryID).ToList();
                        foreach (var art in childs)
                        {
                            art.IsParent = false;
                            art.ParentID = cat.CategoryID; // Gán ID của cha cho dòng con
                            art.UniqueKey = "ART_" + art.ArticleID;
                            finalResult.Add(art);
                        }
                    }
                }

                return finalResult;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                totalRecord = -1;
                return new List<NewsManage>();
            }
        }

        /// <summary>
        /// Danh sách chuyên mục
        /// </summary>
        /// <returns></returns>
        public List<NewsCategory> NewsCategory_GetList(string? keyword, string? status, int pageIndex, int pageSize, string? logID, out int totalRecord, out int responseCode, out string responseMessage)
        {
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_Keyword", keyword)
                    .AddInput("p_Status", status)
                    .AddInput("p_PageIndex", pageIndex)
                    .AddInput("p_PageSize", pageSize)
                    .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();

                var result = dbHelper.GetListSP<NewsCategory>("CMS_SP_NewsCategory_GetList", pars);
                totalRecord = pars.GetValue<int>("p_TotalRecords");
                responseCode = pars.GetValue<int>("p_ResponseCode");
                responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
                return result;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                totalRecord = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                responseCode = EResponseCode.EXCEPTION_DATABASE.Id;
                responseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
                return new List<NewsCategory>();
            }
        }

        /// <summary>
        /// Chi tiết chuyên mục theo ID
        /// </summary>
        public NewsCategoryDetail? NewsCategory_GetById(int categoryID, string? logID, out int totalRecord, out int responseCode, out string responseMessage)
        {
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_CategoryID", categoryID)
                    .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();

                var result = dbHelper.GetListSP<NewsCategoryDetail>("CMS_SP_NewsCategory_GetById", pars);
                totalRecord = pars.GetValue<int>("p_TotalRecords");
                responseCode = pars.GetValue<int>("p_ResponseCode");
                responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
                return result?.FirstOrDefault();
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                totalRecord = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                responseCode = EResponseCode.EXCEPTION_DATABASE.Id;
                responseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
                return null;
            }
        }

        /// <summary>
        /// Insert chuyên mục
        /// </summary>
        /// <param name="req"></param>
        /// </returns>
        public BaseActionResponse NewsCategory_Insert(NewsCategoryInsert_DbReq requestData, string? logID, out int newCategoryID)
        {
            var response = new BaseActionResponse();
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_CategoryName", requestData.CategoryName)
                    .AddInput("p_Slug", requestData.Slug)
                    .AddInput("p_SubTags", requestData.SubTags)
                    .AddInput("p_Status", requestData.Status)
                    .AddInput("p_CreatedBy", requestData.CreatedBy)
                    .AddOutput("p_NewCategoryID", MySqlDbType.Int32)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();

                dbHelper.ExecuteNonQuerySP("CMS_SP_NewsCategory_Insert", pars);

                newCategoryID = pars.GetValue<int>("p_NewCategoryID");
                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                newCategoryID = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
            }
            return response;
        }

        /// <summary>
        /// Update chuyên mục>
        /// <param name="req"></param>
        public BaseActionResponse NewsCategory_Update(NewsCategoryUpdate_DbReq requestData, string? logID)
        {
            var response = new BaseActionResponse();
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_CategoryID", requestData.CategoryID)
                    .AddInput("p_CategoryName", requestData.CategoryName)
                    .AddInput("p_Slug", requestData.Slug)
                    .AddInput("p_SubTags", requestData.SubTags)
                    .AddInput("p_Status", requestData.Status)
                    .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();
                dbHelper.ExecuteNonQuerySP("CMS_SP_NewsCategory_Update", pars);

                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
            }
            return response;
        }

        /// <summary>
        /// Thay đổi trạng thái chuyên mục
        /// </summary>
        public BaseActionResponse NewsCategory_ToggleStatus(NewsCategoryToggleStatus_DbReq requestData, string? logID)
        {
            var response = new BaseActionResponse();
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_CategoryID", requestData.CategoryID)
                    .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();
                dbHelper.ExecuteNonQuerySP("CMS_SP_NewsCategory_ToggleStatus", pars);

                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
            }
            return response;
        }

        /// <summary>
        /// Xóa chuyên mục
        /// </summary>
        public BaseActionResponse NewsCategory_Delete(NewsCategoryDelete_DbReq requestData, string? logID)
        {
            var response = new BaseActionResponse();
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_CategoryID", requestData.CategoryID)
                    .AddInput("p_DeletedBy", requestData.DeletedBy)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();
                dbHelper.ExecuteNonQuerySP("CMS_SP_NewsCategory_Delete", pars);

                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE_CONNECT.Name;
            }
            return response;
        }

        /// <summary>
        /// Danh sách bài viết (phẳng, phân trang, filter)
        /// </summary>
        public List<NewsArticleListItem> NewsArticle_GetList(string keyword, int? categoryID, string status, DateTime? fromDate, DateTime? toDate, int pageIndex, int pageSize, string logID, out int totalRecord, out int code, out string message)
        {
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_Keyword", keyword)
                    .AddInput("p_CategoryID", categoryID)
                    .AddInput("p_Status", status)
                    .AddInput("p_FromDate", fromDate)
                    .AddInput("p_ToDate", toDate)
                    .AddInput("p_PageIndex", pageIndex)
                    .AddInput("p_PageSize", pageSize)
                    .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();
                var result = dbHelper.GetListSP<NewsArticleListItem>("CMS_SP_NewsArticle_GetList", pars);

                totalRecord = pars.GetValue<int>("p_TotalRecords");
                code = pars.GetValue<int>("p_ResponseCode");
                message = pars.GetValue<string>("p_ResponseMessage") ?? "";

                return result;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);

                totalRecord = 0;
                code = EResponseCode.EXCEPTION_DATABASE.Id;
                message = EResponseCode.EXCEPTION_DATABASE.Name;

                return new List<NewsArticleListItem>();
            }
        }

        /// <summary>
        /// Thông tin tin tức
        /// </summary>
        /// <returns></returns>
        public NewsArticle? NewsArticle_GetById(int articleID, string logID, out int responseCode, out string responseMessage)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ArticleID", articleID)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var result = dbHelper.GetInstanceSP<NewsArticle>("CMS_SP_NewsArticle_GetById", pars);
            responseCode = pars.GetValue<int>("p_ResponseCode");
            responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return result;
        }

        /// <summary>
        /// Insert tin tức
        /// </summary>
        /// <param name="req"></param>
        /// </returns>
        public BaseActionResponse NewsArticle_Insert(NewsArticleInsert_DbReq req, string logID, out int newArticleID)
        {
            var response = new BaseActionResponse();
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_Title", req.Title)
                    .AddInput("p_SubTag", req.SubTag)
                    .AddInput("p_Description", req.Description)
                    .AddInput("p_CategoryID", req.CategoryID)
                    .AddInput("p_ThumbnailUrl", req.ThumbnailUrl)
                    .AddInput("p_ContentHTML", req.ContentHTML)
                    .AddInput("p_PublishedAt", req.PublishedAt)
                    .AddInput("p_Status", req.Status)
                    .AddInput("p_CreatedBy", req.CreatedBy)
                    .AddInput("p_Slug", req.Slug)
                    .AddInput("p_SeoTitle", req.SeoTitle)
                    .AddInput("p_SeoDescription", req.SeoDescription)
                    .AddInput("p_SeoKeyword", req.SeoKeyword)
                    .AddInput("p_SeoImage", req.SeoImage)
                    .AddOutput("p_NewArticleID", MySqlDbType.Int32)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();

                dbHelper.ExecuteNonQuerySP("CMS_SP_NewsArticle_Insert", pars);

                newArticleID = pars.GetValue<int>("p_NewArticleID");
                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                newArticleID = 0;
                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE.Name;
            }
            return response;
        }

        /// <summary>
        /// Update tin tức
        /// <param name="req"></param>
        public BaseActionResponse NewsArticle_Update(NewsArticleUpdate_DbReq req, string logID)
        {
            var response = new BaseActionResponse();
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_ArticleID", req.ArticleID)
                    .AddInput("p_Title", req.Title)
                    .AddInput("p_SubTag", req.SubTag)
                    .AddInput("p_Description", req.Description)
                    .AddInput("p_CategoryID", req.CategoryID)
                    .AddInput("p_ThumbnailUrl", req.ThumbnailUrl)
                    .AddInput("p_ContentHTML", req.ContentHTML)
                    .AddInput("p_PublishedAt", req.PublishedAt)
                    .AddInput("p_Status", req.Status)
                    .AddInput("p_Slug", req.Slug)
                    .AddInput("p_SeoTitle", req.SeoTitle)
                    .AddInput("p_SeoDescription", req.SeoDescription)
                    .AddInput("p_SeoKeyword", req.SeoKeyword)
                    .AddInput("p_SeoImage", req.SeoImage)
                    .AddInput("p_UpdatedBy", req.UpdatedBy)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();
                dbHelper.ExecuteNonQuerySP("CMS_SP_NewsArticle_Update", pars);

                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE.Name;
            }
            return response;
        }

        /// <summary>
        /// Thay đổi trạng thái tin tức
        /// </summary>
        public BaseActionResponse NewsArticle_ToggleStatus(int articleID, string? updatedBy, string logID)
        {
            var response = new BaseActionResponse();
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_ArticleID", articleID)
                    .AddInput("p_UpdatedBy", updatedBy)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();
                dbHelper.ExecuteNonQuerySP("CMS_SP_NewsArticle_ToggleStatus", pars);

                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE.Name;
            }
            return response;
        }

        /// <summary>
        /// Xóa tin tức
        /// </summary>
        public BaseActionResponse NewsArticle_Delete(int articleID, string? deletedBy, string logID)
        {
            var response = new BaseActionResponse();
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_ArticleID", articleID)
                    .AddInput("p_DeletedBy", deletedBy)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();
                dbHelper.ExecuteNonQuerySP("CMS_SP_NewsArticle_Delete", pars);

                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                response.ResponseCode = EResponseCode.EXCEPTION_DATABASE.Id;
                response.ResponseMessage = EResponseCode.EXCEPTION_DATABASE.Name;
            }
            return response;
        }
        #endregion

    }
}
