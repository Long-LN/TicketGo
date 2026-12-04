using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.Admin.Models;
using APIClient.Ticket.CDN.IAPIClient;
using CMS.Helpers;
using CMS.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Minio.DataModel;
using Model.Admin;
using Microsoft.Extensions.Logging.Abstractions;

namespace CMS.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class ShowController : Controller
    {

        private readonly IShowClient _showClient;
        private readonly IMediaClient mediaClient;
        private readonly ICategoryClient _categoryClient;
        private readonly ILogger<ShowController> logger;
        private static readonly Dictionary<int, string> ShowCategoryNames = new()
        {
            { 1, "Biểu diễn nghệ thuật" }, { 2, "Xiếc" }, { 3, "Nhạc kịch" },
            { 4, "Kịch nói" }, { 5, "Ca múa nhạc thiếu nhi" }, { 6, "Nghệ thuật truyền thống" }
        };

        public ShowController(IShowClient showClient, IMediaClient mediaClient, ICategoryClient categoryClient, ILogger<ShowController>? logger = null)
        {
            _showClient = showClient;
            this.mediaClient = mediaClient;
            _categoryClient = categoryClient;
            this.logger = logger ?? NullLogger<ShowController>.Instance;
        }

        [AllowPermission("ShowManager", UserPermission.IsRead)]
        public async Task<IActionResult> ShowManager()
        {
            var categories = await GetShowCategories();
            if (categories.ResponseCode <= 0)
            {
                return StatusCode(502, categories);
            }
            ViewBag.Categories = categories.Data;
            return View();
        }

        [AllowPermission("ShowManager", UserPermission.IsRead)]
        public async Task<IActionResult> ShowGetList(ClientRequest.TicketAPIsAdmin.ShowGetList requestData)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
            }
            requestData.PageIndex = Math.Max(1, requestData.PageIndex);
            requestData.PageSize = requestData.PageSize <= 0 ? 10 : requestData.PageSize;
            var shows = await _showClient.GetListShowResult(requestData);
            if (shows.ResponseCode <= 0)
            {
                return StatusCode(502, shows);
            }
            ViewBag.PageIndex = requestData.PageIndex;
            ViewBag.PageSize = requestData.PageSize;
            return PartialView(shows.Data);
        }

        [AllowPermission("ShowManager", UserPermission.IsRead)]
        public Task<IActionResult> ShowGetDetails(ClientRequest.TicketAPIsAdmin.ShowGetDetail requestData)
        {
            return ShowDetails(requestData.ShowID, true);
        }

        [AllowPermission("ShowManager", UserPermission.IsInsert)]
        public Task<IActionResult> ShowCreate()
        {
            return ShowDetails(0, false);
        }

        [AllowPermission("ShowManager", UserPermission.IsUpdate)]
        public Task<IActionResult> ShowEdit(ClientRequest.TicketAPIsAdmin.ShowGetDetail requestData)
        {
            if (requestData.ShowID <= 0)
            {
                return Task.FromResult<IActionResult>(BadRequest());
            }
            return ShowDetails(requestData.ShowID, false);
        }

        private async Task<IActionResult> ShowDetails(int id, bool readOnly)
        {
            if (id < 0 || (readOnly && id == 0))
            {
                return BadRequest();
            }
            var show = new ClientResponse.TicketAPIsAdmin.ShowDto { Status = "DRAFT" };
            if (id > 0)
            {
                var result = await _showClient.GetDetailShowResult(new ClientRequest.TicketAPIsAdmin.ShowGetDetail { ShowID = id });
                if (result.ResponseCode <= 0)
                {
                    return StatusCode(502, result);
                }
                show = result.Data.ShowInfo;
            }
            var categories = await GetShowCategories();
            if (categories.ResponseCode <= 0)
            {
                return StatusCode(502, categories);
            }
            ViewBag.Categories = categories.Data;
            ViewBag.Readonly = readOnly;
            return PartialView("ShowGetDetails", show);
        }

        private async Task<DataResponsive<List<ClientResponse.TicketAPIsAdmin.CategoryDto>>> GetShowCategories()
        {
            var result = await _showClient.GetCategoryListResult();
            if (result == null || (result.ResponseCode > 0 && result.Data == null))
            {
                return new DataResponsive<List<ClientResponse.TicketAPIsAdmin.CategoryDto>>()
                    .returnData(EResponseCode.EXCEPTION, "Không tải được thể loại show.");
            }
            if (result.ResponseCode <= 0)
            {
                return result;
            }
            var categories = result.Data.Where(category => category != null && ShowCategoryNames.ContainsKey(category.CategoryID))
                .OrderBy(category => category.CategoryID).ToList();
            // Không đoán mã mới hoặc mở form với danh mục thiếu/sai ánh xạ.
            if (categories.Count != ShowCategoryNames.Count || categories.Select(category => category.CategoryID).Distinct().Count() != ShowCategoryNames.Count
                || categories.Any(category => category.CategoryName != ShowCategoryNames[category.CategoryID]))
            {
                return new DataResponsive<List<ClientResponse.TicketAPIsAdmin.CategoryDto>>()
                    .returnData(EResponseCode.EXCEPTION, "Danh mục thể loại show chưa khớp sáu thể loại chính thức. Vui lòng kiểm tra lại.");
            }
            result.Data = categories;
            return result;
        }

        [HttpPost]
        [AllowPermission("ShowManager", UserPermission.IsInsert)]
        public Task<IActionResult> InsertShow([FromForm] SaveShowModel requestData)
        {
            if (requestData.ShowID != 0)
            {
                return Task.FromResult<IActionResult>(BadRequest());
            }
            return SaveShow(requestData);
        }

        [HttpPost]
        [AllowPermission("ShowManager", UserPermission.IsUpdate)]
        public Task<IActionResult> UpdateShow([FromForm] SaveShowModel requestData)
        {
            if (requestData.ShowID <= 0)
            {
                return Task.FromResult<IActionResult>(BadRequest());
            }
            return SaveShow(requestData);
        }

        /// <summary>
        /// Lưu thông tin show và xử lý ảnh tải mới theo kết quả lưu.
        /// </summary>
        private async Task<IActionResult> SaveShow(SaveShowModel requestData)
        {
            if (!ModelState.IsValid)
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Dữ liệu nhập không hợp lệ."));
            }
            // Các trường độc lập phải được kiểm tra trước khi đọc show để khôi phục thể loại cũ.
            string? inputError = null;
            if (string.IsNullOrWhiteSpace(requestData.ShowName))
            {
                inputError = "Vui lòng nhập tên show.";
            }
            else if (requestData.ShowName.Length > 150)
            {
                inputError = "Tên show không được vượt quá 150 ký tự.";
            }
            else if (requestData.Audience?.Length > 100)
            {
                inputError = "Đối tượng không được vượt quá 100 ký tự.";
            }
            if (inputError != null)
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, inputError));
            }
            var mediaRoot = HttpContext.RequestServices.GetRequiredService<IConfiguration>()["ImageUrlOptions:ImageRootUrl"];
            string? invalidField = null;
            if (!string.IsNullOrEmpty(requestData.ShowCode) && !ContentSecurity.IsAllowedFolder($"Shows/{requestData.ShowCode}"))
            {
                invalidField = "ShowCode";
            }
            else if (!ContentSecurity.IsImageUrl(requestData.AvatarUrl, mediaRoot, allowWebp: true))
            {
                invalidField = "Avatar";
            }
            else if (!ContentSecurity.IsImageUrl(requestData.PosterUrl, mediaRoot, allowWebp: true))
            {
                invalidField = "Poster";
            }
            else if (!ContentSecurity.IsTrailerUrl(requestData.TrailerUrl, mediaRoot))
            {
                invalidField = "TrailerUrl";
            }
            else if (requestData.GalleryUrlsJson?.Any(url => string.IsNullOrEmpty(url) || !ContentSecurity.IsImageUrl(url, mediaRoot, allowWebp: true)) == true)
            {
                invalidField = "Gallery";
            }
            if (invalidField != null)
            {
                var trailerRejected = invalidField == "TrailerUrl";
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                    trailerRejected ? "Link trailer không hợp lệ. Vui lòng kiểm tra định dạng đường dẫn."
                        : "Đường dẫn media hoặc mã show không hợp lệ."));
            }
            requestData.Description = ContentSecurity.SanitizeHtml(requestData.Description, allowImages: false);
            if (requestData.GalleryChanged || requestData.ShowID == 0)
            {
                requestData.GalleryUrlsJson ??= new List<string>();
            }
            ClientResponse.TicketAPIsAdmin.ShowDto? existingShow = null;
            if (requestData.ShowID > 0)
            {
                var existing = await _showClient.GetDetailShowResult(new ClientRequest.TicketAPIsAdmin.ShowGetDetail { ShowID = requestData.ShowID });
                if (existing != null && existing.ResponseCode <= 0)
                {
                    return Json(existing);
                }
                if (existing?.Data?.ShowInfo == null)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION, "Không tải được thông tin show. Chưa lưu thay đổi."));
                }
                if (!string.IsNullOrEmpty(requestData.Status) && requestData.Status != existing.Data.ShowInfo.Status)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Trạng thái đã thay đổi. Vui lòng tải lại thông tin show."));
                }
                existingShow = existing.Data.ShowInfo;
                requestData.Status = existingShow.Status;
                requestData.PosterUrl = existingShow.PosterUrl;
                if (requestData.CategoriesChanged == false)
                {
                    if (existingShow.CategoryIdsJson == null)
                    {
                        return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION, "Không tải được thể loại đã lưu. Chưa lưu thay đổi."));
                    }
                    requestData.CategoryIdsJson = existingShow.CategoryIdsJson.ToList();
                }
            }
            else
            {
                requestData.Status = string.IsNullOrEmpty(requestData.Status) ? "DRAFT" : requestData.Status;
                if (requestData.Status != "DRAFT")
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Chuyển trạng thái không hợp lệ"));
                }
            }
            var error = ShowValidation.Validate(requestData.ShowName, requestData.CategoryIdsJson, requestData.Audience);
            if (error != null)
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, error.Replace("loại hình", "thể loại")));
            }
            if ((existingShow == null || requestData.CategoriesChanged != false)
                && requestData.CategoryIdsJson!.Any(id => !ShowCategoryNames.ContainsKey(id)))
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng chọn trong sáu thể loại chính thức."));
            }
            var newUploads = new Dictionary<string, string>(StringComparer.Ordinal); // Chỉ thu hồi ảnh thuộc lần tải này.
            var protectedPaths = new HashSet<string>(StringComparer.Ordinal);
            var protectedUrls = (existingShow?.GalleryUrlsJson ?? new List<string>())
                .Concat(requestData.GalleryUrlsJson ?? new List<string>())
                .Concat(new[] { existingShow?.AvatarUrl, existingShow?.PosterUrl, requestData.AvatarUrl, requestData.PosterUrl });
            foreach (var url in protectedUrls)
            {
                if (ContentSecurity.TryGetMediaPath(url, mediaRoot, out var path))
                {
                    protectedPaths.Add(path);
                }
            }
            var listFileUpload = new List<IFormFile>();
            var uploadsSucceeded = false;
            if (requestData.AvatarImage != null)
            {
                listFileUpload.Add(requestData.AvatarImage);
            }

            if (requestData.PosterImage != null)
            {
                listFileUpload.Add(requestData.PosterImage);
            }

            if (requestData.PostersImage != null && requestData.PostersImage.Any())
            {
                listFileUpload.AddRange(requestData.PostersImage);
            }
            using var saveScope = BestEffortDiagnostics.BeginScope(() => logger.BeginScope(new Dictionary<string, object>
            {
                ["Operation"] = requestData.ShowID > 0 ? "Update" : "Create",
                ["CorrelationId"] = HttpContext.TraceIdentifier
            }));
            if (listFileUpload.Any())
            {
                if (string.IsNullOrEmpty(requestData.ShowCode))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                        "Tải tệp hiện cần mã show để xác định thư mục media. Chưa lưu show."));
                }
                if (listFileUpload.Any(file => file.Length <= 0 || file.Length > 20 * 1024 * 1024
                    || Path.GetExtension(file.FileName).ToLowerInvariant() is not (".png" or ".jpg" or ".jpeg" or ".webp")))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                        "Vui lòng chọn ảnh PNG, JPG, JPEG hoặc WebP tĩnh không quá 20 MiB."));
                }
                var listUploadResults = new List<DataResponsive>();
                var uploadIndex = 0;
                var galleryOffset = (requestData.AvatarImage != null ? 1 : 0) + (requestData.PosterImage != null ? 1 : 0);
                try
                {
                    // Tải từng file để còn thu hồi được ảnh trước đó nếu file sau tải lỗi.
                    foreach (var file in listFileUpload)
                    {
                        var index = uploadIndex++;
                        var role = requestData.AvatarImage != null && index == 0 ? "Avatar"
                            : requestData.PosterImage != null && index == galleryOffset - 1 ? "Poster" : "Gallery";
                        using var uploadScope = BestEffortDiagnostics.BeginScope(() => logger.BeginScope(new Dictionary<string, object?>
                        {
                            ["MediaRole"] = role,
                            ["GalleryIndex"] = role == "Gallery" ? index - galleryOffset + 1 : null,
                            ["GalleryCount"] = role == "Gallery" ? listFileUpload.Count - galleryOffset : null,
                            ["FileSize"] = file.Length
                        }));
                        var results = (await mediaClient.UploadMultiImage(new APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.UploadMultiImageRequestData
                        {
                            Files = new List<IFormFile> { file },
                            FilePath = $"Shows/{requestData.ShowCode}"
                        }))?.ToList();
                        foreach (var result in results ?? new List<DataResponsive>())
                        {
                            if (result?.ResponseCode > 0 && ContentSecurity.TryGetMediaPath(result.Extend, mediaRoot, out var path)
                                && !protectedPaths.Contains(path))
                            {
                                newUploads.TryAdd(path, result.Extend);
                            }
                        }
                        if (results == null || results.Count != 1 || results[0] == null || results[0].ResponseCode <= 0
                            || string.IsNullOrEmpty(results[0].Extend) || !ContentSecurity.IsImageUrl(results[0].Extend, mediaRoot, allowWebp: true))
                        {
                            BestEffortDiagnostics.Write(() =>
                            {
                                var failureCategory = results == null || results.Count != 1 || results[0] == null
                                    ? "INVALID_UPLOAD_RESPONSE" : results[0].ResponseCode <= 0 ? "CDN_APPLICATION_FAILURE"
                                    : string.IsNullOrEmpty(results[0].Extend) ? "INVALID_UPLOAD_RESPONSE" : "INVALID_RETURNED_MEDIA_URL";
                                logger.LogError("Show image upload failed. Stage={Stage} FailureCategory={FailureCategory} ApplicationCode={ApplicationCode}",
                                    "response", failureCategory, results?.FirstOrDefault()?.ResponseCode);
                            });
                            await CleanupNewUploads(newUploads.Values, null);
                            return Json(new DataResponsive().returnData(EResponseCode.FAIL, "Tải ảnh thất bại. Chưa lưu show."));
                        }
                        listUploadResults.Add(results[0]);
                    }
                    uploadsSucceeded = true;
                }
                catch
                {
                    await CleanupNewUploads(newUploads.Values, null);
                    return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION, "Tải media thất bại. Chưa lưu show."));
                }
                if (requestData.AvatarImage != null)
                {
                    var avatarUpload = listUploadResults[0];
                    listUploadResults.RemoveAt(0);
                    requestData.AvatarUrl = avatarUpload.Extend;
                }

                if (requestData.PosterImage != null)
                {
                    requestData.PosterUrl = listUploadResults[0].Extend;
                    listUploadResults.RemoveAt(0);
                }

                // Danh sách rỗng là xóa hết ảnh cũ; ảnh tải mới được ghép vào danh sách giữ lại.
                if (requestData.PostersImage != null && requestData.PostersImage.Any())
                {
                    var galleryUpload = listUploadResults;
                    requestData.GalleryUrlsJson ??= existingShow?.GalleryUrlsJson?.ToList() ?? new List<string>();
                    requestData.GalleryUrlsJson.AddRange(galleryUpload.Select(x => x.Extend));
                }
            }
            var saveStarted = false;
            try
            {
                if (requestData.ShowID > 0)
                {
                    // Service thu hồi ảnh đã lưu; CMS chỉ thu hồi ảnh mới chưa được lưu.
                    var requestUpdate = new ClientRequest.TicketAPIsAdmin.ShowUpdate
                    {
                        SubTitle = requestData.DetailsSubmitted ? requestData.SubTitle : existingShow!.SubTitle,
                        Producer = requestData.DetailsSubmitted ? requestData.Producer : existingShow!.Producer,
                        SuitableVenue = requestData.DetailsSubmitted ? requestData.SuitableVenue : existingShow!.SuitableVenue,
                        WorkOrigin = requestData.DetailsSubmitted ? requestData.WorkOrigin : existingShow!.WorkOrigin,
                        CoreValuesJson = requestData.CoreValuesChanged ? ShowContent.Write(requestData.CoreValues) ?? "[]" : existingShow!.CoreValuesJson,
                        RolesJson = requestData.RolesChanged ? ShowContent.Write(requestData.Roles) ?? "[]" : existingShow!.RolesJson,
                        ShowID = requestData.ShowID,
                        ShowCode = requestData.ShowCode,
                        ShowName = requestData.ShowName,
                        ShortDescription = requestData.ShortDescription,
                        Description = requestData.Description,
                        Director = existingShow!.Director,
                        Performers = existingShow.Performers,
                        Audience = requestData.Audience,
                        AvatarUrl = requestData.AvatarUrl,
                        PosterUrl = requestData.PosterUrl,
                        TrailerUrl = requestData.TrailerUrl,
                        Status = requestData.Status,
                        CategoryIdsJson = requestData.CategoryIdsJson,
                        GalleryUrlsJson = requestData.GalleryUrlsJson,
                        ModifiedBy = IdentityHelper.Username
                    };
                    saveStarted = true;
                    var shows = await _showClient.UpdateShow(requestUpdate);
                    if (uploadsSucceeded && (shows == null || shows.ResponseCode <= 0))
                    {
                        BestEffortDiagnostics.Write(() => logger.LogError("Show save failed after image upload. Stage={Stage} FailureCategory={FailureCategory} ApplicationCode={ApplicationCode}",
                            "show-save", "UPLOAD_SUCCEEDED_SHOW_SAVE_FAILED", shows?.ResponseCode));
                    }
                    await CleanupNewUploads(newUploads.Values, shows?.ResponseCode ?? EResponseCode.EXCEPTION.Id);
                    return Json(shows);
                }
                else
                {
                    var requestInsert = new ClientRequest.TicketAPIsAdmin.ShowInsert
                    {
                        SubTitle = requestData.SubTitle,
                        Producer = requestData.Producer,
                        SuitableVenue = requestData.SuitableVenue,
                        WorkOrigin = requestData.WorkOrigin,
                        CoreValuesJson = ShowContent.Write(requestData.CoreValues),
                        RolesJson = ShowContent.Write(requestData.Roles),
                        ShowCode = requestData.ShowCode,
                        ShowName = requestData.ShowName,
                        ShortDescription = requestData.ShortDescription,
                        Description = requestData.Description,
                        Director = requestData.Director,
                        Performers = requestData.Performers,
                        Audience = requestData.Audience,
                        AvatarUrl = requestData.AvatarUrl,
                        PosterUrl = requestData.PosterUrl,
                        TrailerUrl = requestData.TrailerUrl,
                        CategoryIdsJson = requestData.CategoryIdsJson,
                        GalleryUrlsJson = requestData.GalleryUrlsJson,
                        Status = requestData.Status,
                        CreatedBy = IdentityHelper.Username
                    };
                    saveStarted = true;
                    var shows = await _showClient.InsertShow(requestInsert);
                    if (uploadsSucceeded && (shows == null || shows.ResponseCode <= 0))
                    {
                        BestEffortDiagnostics.Write(() => logger.LogError("Show save failed after image upload. Stage={Stage} FailureCategory={FailureCategory} ApplicationCode={ApplicationCode}",
                            "show-save", "UPLOAD_SUCCEEDED_SHOW_SAVE_FAILED", shows?.ResponseCode));
                    }
                    await CleanupNewUploads(newUploads.Values, shows?.ResponseCode ?? EResponseCode.EXCEPTION.Id);
                    return Json(shows);
                }
            }
            catch (Exception ex)
            {
                if (uploadsSucceeded && saveStarted)
                {
                    BestEffortDiagnostics.Write(() => logger.LogError("Show save outcome is uncertain. Stage={Stage} FailureCategory={FailureCategory} OutcomeUnknown={OutcomeUnknown} ExceptionType={ExceptionType}",
                        "show-save", "UPLOAD_SUCCEEDED_SHOW_SAVE_FAILED", true, ex.GetType().Name));
                }
                if (!saveStarted)
                {
                    await CleanupNewUploads(newUploads.Values, null);
                }
                // Sau khi gửi yêu cầu, ngoại lệ không chứng minh được cơ sở dữ liệu chưa lưu.
                throw;
            }
        }

        /// <summary>
        /// Xóa ảnh tải mới trước khi gửi yêu cầu lưu hoặc khi kết quả lưu xác nhận thất bại.
        /// </summary>
        private async Task CleanupNewUploads(IEnumerable<string> uploadedUrls, int? saveResponseCode)
        {
            // null chỉ dùng trước khi gửi lưu; -99 xác nhận rollback, kết quả chưa rõ phải giữ ảnh.
            if (saveResponseCode.HasValue && saveResponseCode.Value != -1 && saveResponseCode.Value != -2
                && saveResponseCode.Value != -3 && saveResponseCode.Value != -99
                && saveResponseCode.Value != EResponseCode.INPUT_EMPTY_OR_INVALID.Id
                && saveResponseCode.Value != EResponseCode.DATA_NOT_FOUND.Id)
            {
                return;
            }
            foreach (var url in uploadedUrls)
            {
                try
                {
                    var result = await mediaClient.DeleteObject(new APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.DeleteObjectByFullPathRequestData { FullPath = url });
                    if (result == null || result.ResponseCode <= 0)
                    {
                        BestEffortDiagnostics.Write(() => logger.LogWarning("Show image cleanup failed. Stage={Stage} FailureCategory={FailureCategory} ApplicationCode={ApplicationCode}",
                            "cleanup", "UPLOAD_CLEANUP_FAILURE", result?.ResponseCode));
                    }
                }
                catch (Exception ex)
                {
                    BestEffortDiagnostics.Write(() => logger.LogError("Show image cleanup failed. Stage={Stage} FailureCategory={FailureCategory} ExceptionType={ExceptionType}",
                        "cleanup", "UPLOAD_CLEANUP_FAILURE", ex.GetType().Name));
                }
            }
        }

        [HttpPost]
        [AllowPermission("ShowManager", UserPermission.IsDelete)]
        public async Task<IActionResult> DeleteShow([FromForm] ClientRequest.TicketAPIsAdmin.ShowDelete requestData)
        {
            requestData.ModifiedBy = IdentityHelper.Username;
            var shows = await _showClient.DeleteShow(requestData);
            return Json(shows);
        }
        [HttpPost]
        [AllowPermission("ShowManager", UserPermission.IsUpdate)]
        public async Task<IActionResult> ChangeStatus([FromForm] ClientRequest.TicketAPIsAdmin.ShowChangeStatus requestData)
        {
            requestData.ModifiedBy = IdentityHelper.Username;
            var shows = await _showClient.ChangeStatus(requestData);
            return Json(shows);
        }

        
    }
}
