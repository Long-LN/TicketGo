using APIClient.Ticket.CDN.IAPIClient;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Hangfire;
using Lib.Redis;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Model.Admin;
using Model.Admin.Enums;
using Model.CDN;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Service.Admin.Helper;
using Service.Admin.IService;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace Service.Admin.Service
{
    public class ShowService : IShowService
    {
        private readonly IShowDAO showDAO;
        private readonly IMediaClient mediaClient;

        public ShowService(IShowDAO showDAO, IMediaClient mediaClient)
        {
            this.showDAO = showDAO;
            this.mediaClient = mediaClient;
        }

        #region Shows
        public async Task<DataResponsive<ShowGetList_ResponseData>> GetListShow(ShowGetList_RequestData requestData)
        {
            var responseData = new DataResponsive<ShowGetList_ResponseData>();
            var returnData = new ShowGetList_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");
            try
            {
                if (requestData.PageIndex <= 0 || requestData.PageSize <= 0 || requestData.FromDate > requestData.ToDate || requestData.Audience?.Length > 100
                    || (!string.IsNullOrEmpty(requestData.Status) && requestData.Status != "ALL" && EStatusShow.GetById(requestData.Status) == null))
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
                }

                var daoReq = new GetShowListRequest
                {
                    Keyword = requestData.Keyword,
                    Status = requestData.Status,
                    CategoryId = requestData.CategoryId,
                    ShowType = requestData.ShowType,
                    TargetAudience = requestData.Audience,
                    FromDate = requestData.FromDate,
                    ToDate = requestData.ToDate,
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                };

                var daoRes = showDAO.GetShowList(daoReq);
                if (daoRes == null)
                {
                    return responseData.returnData(EResponseCode.EXCEPTION);
                }
                if (daoRes.ResponseCode <= 0)
                {
                    return responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                }
                if (daoRes.Shows != null)
                {
                    returnData.Shows = daoRes.Shows.Select(x =>
                    {
                        return new ShowGenaralInfo
                        {
                            ShowID = x.ShowID,
                            ShowCode = x.ShowCode,
                            ShowName = x.ShowName,
                            ShowType = x.ShowType,
                            SubTitle = x.SubTitle,
                            Producer = x.Producer,
                            SuitableVenue = x.SuitableVenue,
                            WorkOrigin = x.WorkOrigin,
                            CoreValuesJson = x.CoreValuesJson,
                            RolesJson = x.RolesJson,
                            Audience = x.TargetAudience,
                            AvatarUrl = x.AvatarUrl,
                            ScheduleCount = x.ScheduleCount,
                            LifetimeScheduleCount = x.LifetimeScheduleCount,
                            PerformanceStatus = x.PerformanceStatus,
                            Status = x.Status,
                            FirstScheduleTime = x.FirstScheduleTime,
                            LastScheduleTime = x.LastScheduleTime,
                            CategoryNames = !string.IsNullOrEmpty(x.CategoryNames) ? x.CategoryNames.Split(", ").ToList() : new List<string>()
                        };
                    }).ToList();
                    returnData.TotalRecords = daoRes.TotalRecords;
                    responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL);
                }

                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
        }

        public async Task<DataResponsive<ShowGetDetail_ResponseData>> GetDetailShow(ShowGetDetail_RequestData requestData)
        {
            var responseData = new DataResponsive<ShowGetDetail_ResponseData>();
            var returnData = new ShowGetDetail_ResponseData();
            try
            {
                if (requestData.ShowID <= 0)
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
                }

                var daoReq = new GetShowByIdRequest { ShowID = requestData.ShowID };
                var daoRes = showDAO.GetShowById(daoReq);

                if (daoRes == null)
                {
                    return responseData.returnData(EResponseCode.EXCEPTION);
                }
                if (daoRes.ResponseCode <= 0)
                {
                    return responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                }
                if (daoRes.ShowInfo != null)
                {
                    var x = daoRes.ShowInfo;
                    var mediaRoot = Config.configuration["ImageUrlOptions:ImageRootUrl"];
                    returnData.ShowInfo = new ShowInfo
                    {
                        ShowID = x.ShowID,
                        ShowCode = x.ShowCode,
                        ShowName = x.ShowName,
                        ShowType = x.ShowType,
                        SubTitle = x.SubTitle,
                        Producer = x.Producer,
                        SuitableVenue = x.SuitableVenue,
                        WorkOrigin = x.WorkOrigin,
                        CoreValuesJson = x.CoreValuesJson,
                        RolesJson = x.RolesJson,
                        Audience = x.TargetAudience,
                        IsOnlineSale = x.IsOnlineSale,
                        IsOfflineSale = x.IsOfflineSale,
                        ShortDescription = x.ShortDescription,
                        Director = x.Director,
                        Performers = x.Performers,
                        AvatarUrl = ContentSecurity.IsImageUrl(x.AvatarUrl, mediaRoot, allowWebp: true) ? x.AvatarUrl : "",
                        PosterUrl = ContentSecurity.IsImageUrl(x.PosterUrl, mediaRoot, allowWebp: true) ? x.PosterUrl : "",
                        TrailerUrl = ContentSecurity.IsTrailerUrl(x.TrailerUrl, mediaRoot) ? x.TrailerUrl : "",
                        Status = x.Status,
                        FirstScheduleTime = x.FirstScheduleTime,
                        LastScheduleTime = x.LastScheduleTime,
                        Description = ContentSecurity.SanitizeHtml(x.Description, allowImages: false),
                        OpenDate = x.OpenDate,
                        CategoryIdsJson = string.IsNullOrWhiteSpace(x.CategoryIdsJson) ? new List<int>()
                            : (JsonConvert.DeserializeObject<List<ShowCategoryDto>>(x.CategoryIdsJson) ?? new()).Select(category => category.CategoryID).ToList(),
                        GalleryUrlsJson = (string.IsNullOrWhiteSpace(x.GalleryJson) ? new List<ShowGalleryInfo>()
                            : JsonConvert.DeserializeObject<List<ShowGalleryInfo>>(x.GalleryJson) ?? new()).Select(image => image.ImageUrl)
                            .Where(url => !string.IsNullOrEmpty(url) && ContentSecurity.IsImageUrl(url, mediaRoot, allowWebp: true)).ToList(),
                        CreateAt = x.CreateAt,
                        CreatedBy = x.CreatedBy,
                        LastModified = x.LastModified,
                        ModifiedBy = x.ModifiedBy
                    };
                    responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);
                }
                else
                {
                    responseData.returnData(EResponseCode.DATA_NOT_FOUND);
                }

                NLogLogger.LogInfo($"responseData: Operation=GetDetailShow ResponseCode={responseData.ResponseCode}");
                return responseData;
            }
            catch (Exception ex)
            {
                BestEffortDiagnostics.Write(() => NLogLogger.LogInfo(
                    $"Show detail failed. ShowId={requestData?.ShowID} ExceptionType={ex.GetType().FullName} HResult={ex.HResult} StackTrace={ex.StackTrace}"));
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"responseData: Operation=GetDetailShow ResponseCode={responseData.ResponseCode}");
                return responseData;
            }
        }

        /// <summary>
        /// Kiểm tra dữ liệu và tạo show ở trạng thái nháp, trả mã show cùng kết quả lưu.
        /// </summary>
        public async Task<DataResponsive<ShowInsert_ResponseData>> InsertShow(ShowInsert_RequestData requestData)
        {
            var responseData = new DataResponsive<ShowInsert_ResponseData>();
            var returnData = new ShowInsert_ResponseData();
            var stage = "Validation";
            LogShowMutation("Insert", stage);
            try
            {
                var error = ShowValidation.Validate(requestData.ShowName,
                    requestData.CategoryIdsJson, requestData.Audience);
                if (error != null)
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, error);
                }

                var mediaRoot = Config.configuration["ImageUrlOptions:ImageRootUrl"];
                if ((!string.IsNullOrEmpty(requestData.ShowCode) && !ContentSecurity.IsAllowedFolder($"Shows/{requestData.ShowCode}"))
                    || !ContentSecurity.IsImageUrl(requestData.AvatarUrl, mediaRoot, allowWebp: true)
                    || !ContentSecurity.IsImageUrl(requestData.PosterUrl, mediaRoot, allowWebp: true))
                {
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Invalid media URL or show code.");
                    return responseData;
                }
                if (!ContentSecurity.IsTrailerUrl(requestData.TrailerUrl, mediaRoot))
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                        "Link trailer không hợp lệ. Vui lòng kiểm tra định dạng đường dẫn.");
                }
                if (requestData.GalleryUrlsJson?.Any(url => string.IsNullOrEmpty(url) || !ContentSecurity.IsImageUrl(url, mediaRoot, allowWebp: true)) == true)
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Invalid media URL or show code.");
                }
                requestData.Status = string.IsNullOrEmpty(requestData.Status) ? "DRAFT" : requestData.Status;
                if (requestData.Status != "DRAFT")
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Chuyển trạng thái không hợp lệ");
                }
                requestData.Description = ContentSecurity.SanitizeHtml(requestData.Description, allowImages: false);
                var categories = ShowCategories.Encode(requestData.CategoryIdsJson!);
                var daoReq = new InsertShowRequest
                {
                    ShowCode = requestData.ShowCode,
                    ShowName = requestData.ShowName,
                    ShowType = categories.ShowType,
                    SubTitle = requestData.SubTitle,
                    Producer = requestData.Producer,
                    SuitableVenue = requestData.SuitableVenue,
                    WorkOrigin = requestData.WorkOrigin,
                    CoreValuesJson = requestData.CoreValuesJson,
                    RolesJson = requestData.RolesJson,
                    ShortDescription = requestData.ShortDescription,
                    Description = requestData.Description,
                    Status = requestData.Status,
                    Director = requestData.Director,
                    Performers = requestData.Performers,
                    TargetAudience = requestData.Audience,
                    AvatarUrl = requestData.AvatarUrl,
                    PosterUrl = requestData.PosterUrl,
                    TrailerUrl = requestData.TrailerUrl,
                    OpenDate = requestData.OpenDate,
                    CategoryIdsJson = categories.CategoryIdsJson,
                    GalleryUrlsJson = requestData.GalleryUrlsJson,
                    CreatedBy = requestData.CreatedBy
                };
                stage = "Persistence";
                LogShowMutation("Insert", stage);
                var daoRes = showDAO.InsertShow(daoReq);
                if (daoRes.ResponseCode <= 0)
                {
                    return responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                }
                returnData.NewShowID = daoRes.NewShowID;
                responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);
                return responseData;
            }
            catch (Exception ex)
            {
                LogShowMutation("Insert", stage, code: EResponseCode.EXCEPTION.Id, exception: ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
            finally
            {
                LogShowMutation("Insert", "Result", returnData.NewShowID, responseData.ResponseCode);
            }
        }

        /// <summary>
        /// Cập nhật thông tin và giữ trạng thái show, chỉ thử thu hồi ảnh cũ không còn dùng sau khi lưu thành công.
        /// </summary>
        public async Task<DataResponsive> UpdateShow(ShowUpdate_RequestData requestData)
        {
            var responseData = new DataResponsive();
            var stage = "Validation";
            LogShowMutation("Update", stage, requestData?.ShowID);
            try
            {
                if (requestData.ShowID <= 0)
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
                }
                stage = "Read";
                LogShowMutation("Update", stage, requestData.ShowID);
                var existing = showDAO.GetShowById(new GetShowByIdRequest { ShowID = requestData.ShowID });
                if (existing == null)
                {
                    return responseData.returnData(EResponseCode.EXCEPTION);
                }
                if (existing.ResponseCode <= 0)
                {
                    return responseData.returnData(existing.ResponseCode, existing.ResponseMessage);
                }
                if (existing.ShowInfo == null)
                {
                    return responseData.returnData(EResponseCode.DATA_NOT_FOUND);
                }
                stage = "Validation";
                var error = ShowValidation.Validate(requestData.ShowName,
                    requestData.CategoryIdsJson, requestData.Audience);
                if (error != null)
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, error);
                }

                var mediaRoot = Config.configuration["ImageUrlOptions:ImageRootUrl"];
                if ((!string.IsNullOrEmpty(requestData.ShowCode) && !ContentSecurity.IsAllowedFolder($"Shows/{requestData.ShowCode}"))
                    || !ContentSecurity.IsImageUrl(requestData.AvatarUrl, mediaRoot, allowWebp: true)
                    || !ContentSecurity.IsImageUrl(requestData.PosterUrl, mediaRoot, allowWebp: true))
                {
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Invalid media URL or show code.");
                    return responseData;
                }
                if (!ContentSecurity.IsTrailerUrl(requestData.TrailerUrl, mediaRoot))
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                        "Link trailer không hợp lệ. Vui lòng kiểm tra định dạng đường dẫn.");
                }
                if (requestData.GalleryUrlsJson?.Any(url => string.IsNullOrEmpty(url) || !ContentSecurity.IsImageUrl(url, mediaRoot, allowWebp: true)) == true)
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Invalid media URL or show code.");
                }
                if (!string.IsNullOrEmpty(requestData.Status) && requestData.Status != existing.ShowInfo.Status)
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Trạng thái đã thay đổi. Vui lòng tải lại thông tin show.");
                }
                var oldMedia = new ShowDto
                {
                    ShowCode = existing.ShowInfo.ShowCode,
                    AvatarUrl = existing.ShowInfo.AvatarUrl,
                    PosterUrl = existing.ShowInfo.PosterUrl,
                    GalleryJson = existing.ShowInfo.GalleryJson
                };
                requestData.Status = existing.ShowInfo.Status;
                requestData.Description = ContentSecurity.SanitizeHtml(requestData.Description, allowImages: false);
                var categories = ShowCategories.Encode(requestData.CategoryIdsJson!);
                var daoReq = new UpdateShowRequest
                {
                    ShowID = requestData.ShowID,
                    ShowCode = requestData.ShowCode,
                    ShowName = requestData.ShowName,
                    ShowType = categories.ShowType,
                    SubTitle = requestData.SubTitle,
                    Producer = requestData.Producer,
                    SuitableVenue = requestData.SuitableVenue,
                    WorkOrigin = requestData.WorkOrigin,
                    CoreValuesJson = requestData.CoreValuesJson,
                    RolesJson = requestData.RolesJson,
                    ShortDescription = requestData.ShortDescription,
                    Description = requestData.Description,
                    Director = requestData.Director,
                    Performers = requestData.Performers,
                    TargetAudience = requestData.Audience,
                    AvatarUrl = requestData.AvatarUrl,
                    PosterUrl = requestData.PosterUrl,
                    TrailerUrl = requestData.TrailerUrl,
                    Status = requestData.Status,
                    CategoryIdsJson = categories.CategoryIdsJson,
                    GalleryUrlsJson = requestData.GalleryUrlsJson,
                    ModifiedBy = requestData.ModifiedBy
                };

                stage = "Persistence";
                LogShowMutation("Update", stage, requestData.ShowID);
                var daoRes = showDAO.UpdateShow(daoReq);
                if (daoRes.ResponseCode <= 0)
                {
                    return responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                }
                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                await CleanupPersistedMedia(requestData.ShowID, oldMedia, daoReq);
                return responseData;
            }
            catch (Exception ex)
            {
                LogShowMutation("Update", stage, requestData?.ShowID, EResponseCode.EXCEPTION.Id, ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
            finally
            {
                LogShowMutation("Update", "Result", requestData?.ShowID, responseData.ResponseCode);
            }
        }

        private static void LogShowMutation(string operation, string stage, int? showId = null, int? code = null, Exception? exception = null)
        {
            // Không ghi thông báo ngoại lệ vì có thể chứa nội dung form.
            BestEffortDiagnostics.Write(() => NLogLogger.LogInfo(
                $"Show mutation: Operation={operation} Stage={stage} ShowId={showId} Code={code} "
                + $"CorrelationId={Activity.Current?.TraceId} ExceptionType={exception?.GetType().FullName} HResult={exception?.HResult}"));
        }

        /// <summary>
        /// Thu hồi ảnh của show sau khi xóa thành công, không đổi kết quả nếu thu hồi lỗi.
        /// </summary>
        public async Task<DataResponsive> DeleteShow(ShowDelete_RequestData requestData)
        {
            var responseData = new DataResponsive();
            try
            {
                if (requestData.ShowID <= 0)
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
                }

                var existing = showDAO.GetShowById(new GetShowByIdRequest { ShowID = requestData.ShowID });
                if (existing == null)
                {
                    return responseData.returnData(EResponseCode.EXCEPTION);
                }
                if (existing.ResponseCode <= 0)
                {
                    return responseData.returnData(existing.ResponseCode, existing.ResponseMessage);
                }
                if (existing.ShowInfo == null)
                {
                    return responseData.returnData(EResponseCode.DATA_NOT_FOUND);
                }

                var oldMedia = new ShowDto
                {
                    ShowCode = existing.ShowInfo.ShowCode,
                    AvatarUrl = existing.ShowInfo.AvatarUrl,
                    PosterUrl = existing.ShowInfo.PosterUrl,
                    GalleryJson = existing.ShowInfo.GalleryJson
                };
                var daoReq = new DeleteShowRequest
                {
                    ShowID = requestData.ShowID,
                    ModifiedBy = requestData.ModifiedBy
                };

                var daoRes = showDAO.DeleteShow(daoReq);
                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                if (daoRes.ResponseCode > 0)
                {
                    await CleanupPersistedMedia(requestData.ShowID, oldMedia, null);
                }

                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
        }

        private async Task CleanupPersistedMedia(int showId, ShowDto oldMedia, UpdateShowRequest? finalState)
        {
            // Local URLs may be reused by other shows or content; retain persisted objects until safe GC exists.
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                return;
            }
            try
            {
                var mediaRoot = Config.configuration["ImageUrlOptions:ImageRootUrl"];
                var oldGallery = (string.IsNullOrWhiteSpace(oldMedia.GalleryJson) ? new List<ShowGalleryInfo>()
                    : JsonConvert.DeserializeObject<List<ShowGalleryInfo>>(oldMedia.GalleryJson) ?? new())
                    .Select(image => image.ImageUrl).ToList();
                var retained = finalState == null ? new List<string>()
                    : (finalState.GalleryUrlsJson ?? oldGallery)
                        .Concat(new[] { finalState.AvatarUrl, finalState.PosterUrl }).ToList();
                var retainedPaths = new HashSet<string>(StringComparer.Ordinal);
                foreach (var url in retained)
                {
                    if (ContentSecurity.TryGetMediaPath(url, mediaRoot, out var path))
                    {
                        retainedPaths.Add(path);
                    }
                }
                if (finalState != null && oldGallery.Concat(new[] { oldMedia.AvatarUrl, oldMedia.PosterUrl })
                    .Any(url => ContentSecurity.TryGetMediaPath(url, mediaRoot, out var path) && !retainedPaths.Contains(path)))
                {
                    // Kết quả đọc lại có thể giữ ảnh mà yêu cầu cập nhật đã bỏ.
                    var persisted = showDAO.GetShowById(new GetShowByIdRequest { ShowID = showId });
                    if (persisted == null || persisted.ResponseCode <= 0 || persisted.ShowInfo == null
                        || persisted.ShowInfo.ShowID != showId)
                    {
                        LogShowMutation("Update", "CleanupRetained", showId, persisted?.ResponseCode);
                        return;
                    }
                    var persistedGallery = string.IsNullOrWhiteSpace(persisted.ShowInfo.GalleryJson) ? new List<ShowGalleryInfo>()
                        : JsonConvert.DeserializeObject<List<ShowGalleryInfo>>(persisted.ShowInfo.GalleryJson) ?? new();
                    foreach (var url in persistedGallery.Select(image => image.ImageUrl)
                        .Concat(new[] { persisted.ShowInfo.AvatarUrl, persisted.ShowInfo.PosterUrl }))
                    {
                        if (ContentSecurity.TryGetMediaPath(url, mediaRoot, out var path))
                        {
                            retainedPaths.Add(path);
                        }
                    }
                }
                var attempted = new HashSet<string>(StringComparer.Ordinal);
                foreach (var url in oldGallery.Concat(new[] { oldMedia.AvatarUrl, oldMedia.PosterUrl }))
                {
                    if (!ContentSecurity.TryGetMediaPath(url, mediaRoot, out var path)
                        // Chỉ thu hồi ảnh trong thư mục upload riêng; giữ ảnh từ thư viện hoặc show khác.
                        || string.IsNullOrWhiteSpace(oldMedia.ShowCode) || !ContentSecurity.IsAllowedFolder($"Shows/{oldMedia.ShowCode}")
                        || !path.StartsWith($"Shows/{oldMedia.ShowCode}/", StringComparison.Ordinal)
                        || retainedPaths.Contains(path) || !attempted.Add(path))
                    {
                        continue;
                    }
                    try
                    {
                        var result = await mediaClient.DeleteObject(new MediaRequest.DeleteObjectByFullPathRequestData { FullPath = url });
                        if (result == null || result.ResponseCode <= 0)
                        {
                            LogShowMutation(finalState == null ? "Delete" : "Update", "Cleanup", showId, result?.ResponseCode);
                        }
                    }
                    catch (Exception ex)
                    {
                        LogShowMutation(finalState == null ? "Delete" : "Update", "Cleanup", showId, exception: ex);
                    }
                }
            }
            catch (Exception ex)
            {
                // JSON cũ hoặc lỗi đọc lại không được biến lần lưu thành công thành thất bại.
                LogShowMutation(finalState == null ? "Delete" : "Update", "CleanupRetained", showId, exception: ex);
            }
        }

        public async Task<DataResponsive> ChangeStatus(ShowChangeStatus_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"requestData: {requestData}");
            try
            {
                if (requestData.ShowID <= 0)
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
                }
                if (string.IsNullOrEmpty(requestData.Status) || EStatusShow.GetById(requestData.Status) == null)
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Chuyển trạng thái không hợp lệ");
                }
                var existing = showDAO.GetShowById(new GetShowByIdRequest { ShowID = requestData.ShowID });
                if (existing == null)
                {
                    return responseData.returnData(EResponseCode.EXCEPTION);
                }
                if (existing.ResponseCode <= 0)
                {
                    return responseData.returnData(existing.ResponseCode, existing.ResponseMessage);
                }
                if (existing.ShowInfo == null)
                {
                    return responseData.returnData(EResponseCode.DATA_NOT_FOUND);
                }
                if (!EStatusShow.CanChangeStatus(existing.ShowInfo.Status, requestData.Status))
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Chuyển trạng thái không hợp lệ");
                }
                if (existing.ShowInfo.Status == requestData.Status)
                {
                    return responseData.returnData(EResponseCode.SUCCESS);
                }

                var daoReq = new ChangeShowStatusRequest
                {
                    ShowID = requestData.ShowID,
                    Status = requestData.Status,
                    ModifiedBy = requestData.ModifiedBy
                };

                var daoRes = showDAO.ChangeStatus(daoReq);
                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);

                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
        }

        #endregion

        #region Categories Mapping
        public async Task<DataResponsive<ShowGetCategories_ResponseData>> GetShowCategories(ShowGetCategories_RequestData requestData)
        {
            var responseData = new DataResponsive<ShowGetCategories_ResponseData>();
            var returnData = new ShowGetCategories_ResponseData();
            try
            {
                var daoReq = new GetShowCategoriesRequest { ShowID = requestData.ShowID };
                var daoRes = showDAO.GetShowCategories(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    returnData.Categories = daoRes.Categories;
                    responseData.returnData(returnData, EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL);
                }

                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
        }

        public async Task<DataResponsive> AssignCategories(ShowCategoryAction_RequestData requestData)
        {
            var responseData = new DataResponsive();
            try
            {
                var daoReq = new ShowCategoryRequest
                {
                    ShowID = requestData.ShowID,
                    CategoryIdsJson = requestData.CategoryIdsJson
                };

                var daoRes = showDAO.AssignCategories(daoReq);
                if (daoRes.ResponseCode > 0)
                {
                    responseData.returnData(EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL);
                }

                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
        }

        public async Task<DataResponsive> RemoveCategories(ShowCategoryAction_RequestData requestData)
        {
            var responseData = new DataResponsive();
            try
            {
                var daoReq = new ShowCategoryRequest
                {
                    ShowID = requestData.ShowID,
                    CategoryIdsJson = requestData.CategoryIdsJson
                };

                var daoRes = showDAO.RemoveCategories(daoReq);
                if (daoRes.ResponseCode > 0)
                {
                    responseData.returnData(EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL);
                }

                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
        }

        public async Task<DataResponsive> ReplaceCategories(ShowCategoryAction_RequestData requestData)
        {
            var responseData = new DataResponsive();
            try
            {
                var daoReq = new ShowCategoryRequest
                {
                    ShowID = requestData.ShowID,
                    CategoryIdsJson = requestData.CategoryIdsJson
                };

                var daoRes = showDAO.ReplaceCategories(daoReq);
                if (daoRes.ResponseCode > 0)
                {
                    responseData.returnData(EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL);
                }

                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"responseData: {responseData}");
                return responseData;
            }
        }
        #endregion
    }
}
