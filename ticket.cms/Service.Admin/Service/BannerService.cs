using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Helper;
using Microsoft.Extensions.Options;
using Model.Admin;
using Service.Admin.Helper;
using Service.Admin.IService;
using System.Text.Json;

namespace Service.Admin.Service
{
    public class BannerService : IBannerService
    {
        private readonly IBannerDAO bannerDAO;
        private readonly IContentMediaService? mediaLifecycle;
        private readonly IOptionsMonitor<ImageUrlOptions> imageUrlOptionsMonitor;

        public BannerService(IBannerDAO bannerDAO, IOptionsMonitor<ImageUrlOptions> imageUrlOptionsMonitor, IContentMediaService? mediaLifecycle = null)
        {
            this.bannerDAO = bannerDAO;
            this.mediaLifecycle = mediaLifecycle;
            this.imageUrlOptionsMonitor = imageUrlOptionsMonitor;
        }

        public Task<DataResponsive<BannerGetList_ResponseData>> GetListBanner(BannerGetList_RequestData requestData)
        {
            var responseData = new DataResponsive<BannerGetList_ResponseData>();
            var returnData = new BannerGetList_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var daoRes = bannerDAO.GetBannerList(new GetBannerListRequest
                {
                    Keyword = requestData.Keyword,
                    CategoryCode = requestData.CategoryCode,
                    BannerType = requestData.BannerType,
                    Status = requestData.Status,
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                });

                returnData.TotalRecords = daoRes.TotalRecords;
                returnData.Banners = daoRes.Banners.Select(source => new BannerGeneralInfo
                {
                    BannerID = source.BannerID,
                    CategoryID = source.CategoryID,
                    CategoryCode = source.CategoryCode,
                    BannerName = source.BannerName,
                    Title = source.Title,
                    BannerType = source.BannerType,
                    Position = source.Position,
                    ImageUrl = ImageUrlResolver.Resolve(source.ImageUrl, imageRootUrl) ?? string.Empty,
                    VideoUrl = source.VideoUrl,
                    RedirectUrl = source.RedirectUrl,
                    ButtonUrl = source.ButtonUrl,
                    Slogan = source.Slogan,
                    Description = source.Description,
                    ButtonText = source.ButtonText,
                    BannerShape = source.BannerShape,
                    PatternImageUrl = ImageUrlResolver.Resolve(source.PatternImageUrl, imageRootUrl),
                    Status = source.Status,
                    CreatedAt = source.CreatedAt,
                    CreatedBy = source.CreatedBy,
                    UpdatedAt = source.UpdatedAt,
                    UpdatedBy = source.UpdatedBy
                }).ToList();
                responseData.returnData(returnData, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<BannerGetDetail_ResponseData>> GetDetailBanner(BannerGetDetail_RequestData requestData)
        {
            var responseData = new DataResponsive<BannerGetDetail_ResponseData>();
            var returnData = new BannerGetDetail_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var daoRes = bannerDAO.GetBannerById(new GetBannerByIdRequest
                {
                    BannerID = requestData.BannerID
                });

                if (daoRes.TotalRecords > 0 && daoRes.BannerInfo != null)
                {
                    var source = daoRes.BannerInfo;
                    returnData.BannerInfo = new BannerInfo
                    {
                        BannerID = source.BannerID,
                        CategoryID = source.CategoryID,
                        CategoryCode = source.CategoryCode,
                        BannerName = source.BannerName,
                        Title = source.Title,
                        BannerType = source.BannerType,
                        Position = source.Position,
                        ImageUrl = ImageUrlResolver.Resolve(source.ImageUrl, imageRootUrl) ?? string.Empty,
                        VideoUrl = source.VideoUrl,
                        RedirectUrl = source.RedirectUrl,
                        ButtonUrl = source.ButtonUrl,
                        Slogan = source.Slogan,
                        Description = source.Description,
                        ButtonText = source.ButtonText,
                        BannerShape = source.BannerShape,
                        PatternImageUrl = ImageUrlResolver.Resolve(source.PatternImageUrl, imageRootUrl),
                        Status = source.Status,
                        CreatedAt = source.CreatedAt,
                        CreatedBy = source.CreatedBy,
                        UpdatedAt = source.UpdatedAt,
                        UpdatedBy = source.UpdatedBy
                    };
                    responseData.returnData(returnData, EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(returnData, EResponseCode.DATA_NOT_FOUND);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return Task.FromResult(responseData);
        }

        public async Task<DataResponsive<BannerInsert_ResponseData>> InsertBanner(BannerInsert_RequestData requestData)
        {
            var responseData = new DataResponsive<BannerInsert_ResponseData>();
            if (!IsValidBannerImage(requestData.ImageUrl, requestData.BannerType == "IMAGE"))
            {
                responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Ảnh phải thuộc thư mục Banner trong kho nội dung HTTPS.");
                return responseData;
            }
            if (!IsValidPatternImage(requestData.PatternImageUrl))
            {
                responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Ảnh họa tiết phải là PNG thuộc thư mục Banner trong kho nội dung HTTPS.");
                return responseData;
            }
            var returnData = new BannerInsert_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                if (mediaLifecycle != null)
                {
                    await mediaLifecycle.ProtectForSave(new[] { requestData.ImageUrl, requestData.PatternImageUrl });
                }
                var daoRes = bannerDAO.InsertBanner(new InsertBannerRequest
                {
                    CategoryCode = requestData.CategoryCode,
                    BannerName = requestData.BannerName,
                    Title = requestData.Title,
                    BannerType = requestData.BannerType,
                    Position = requestData.Position,
                    ImageUrl = NormalizeImageUrl(requestData.ImageUrl, imageRootUrl),
                    VideoUrl = requestData.VideoUrl,
                    RedirectUrl = requestData.RedirectUrl,
                    ButtonUrl = requestData.ButtonUrl,
                    Slogan = requestData.Slogan,
                    Description = requestData.Description,
                    ButtonText = requestData.ButtonText,
                    BannerShape = requestData.BannerShape,
                    PatternImageUrl = NormalizeImageUrl(requestData.PatternImageUrl, imageRootUrl),
                    CreatedBy = requestData.CreatedBy
                });

                returnData.NewBannerID = daoRes.NewBannerID;
                responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return responseData;
        }

        public async Task<DataResponsive> UpdateBanner(BannerUpdate_RequestData requestData)
        {
            var responseData = new DataResponsive();
            if (!IsValidBannerImage(requestData.ImageUrl, false))
            {
                responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Ảnh phải thuộc thư mục Banner trong kho nội dung HTTPS.");
                return responseData;
            }
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                if (!IsValidPatternImage(requestData.PatternImageUrl))
                {
                    var existing = bannerDAO.GetBannerById(new GetBannerByIdRequest
                    {
                        BannerID = requestData.BannerID
                    }).BannerInfo;
                    if (!IsUnchangedPatternImage(requestData.PatternImageUrl, existing))
                    {
                        responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                            "Ảnh họa tiết mới phải là PNG thuộc thư mục Banner trong kho nội dung HTTPS.");
                        return responseData;
                    }
                }
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                if (mediaLifecycle != null)
                {
                    await mediaLifecycle.ProtectForSave(new[] { requestData.ImageUrl, requestData.PatternImageUrl });
                }
                var daoRes = bannerDAO.UpdateBanner(new UpdateBannerRequest
                {
                    BannerID = requestData.BannerID,
                    BannerName = requestData.BannerName,
                    Title = requestData.Title,
                    BannerType = requestData.BannerType,
                    Position = requestData.Position,
                    ImageUrl = requestData.ImageUrl is null ? null :
                        string.IsNullOrWhiteSpace(requestData.ImageUrl) ? string.Empty :
                        NormalizeImageUrl(requestData.ImageUrl, imageRootUrl),
                    VideoUrl = requestData.VideoUrl,
                    RedirectUrl = requestData.RedirectUrl,
                    ButtonUrl = requestData.ButtonUrl,
                    Slogan = requestData.Slogan,
                    Description = requestData.Description,
                    ButtonText = requestData.ButtonText,
                    BannerShape = requestData.BannerShape,
                    PatternImageUrl = requestData.PatternImageUrl is null ? null :
                        string.IsNullOrWhiteSpace(requestData.PatternImageUrl) ? string.Empty :
                        NormalizeImageUrl(requestData.PatternImageUrl, imageRootUrl),
                    UpdatedBy = requestData.UpdatedBy
                });

                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return responseData;
        }

        public Task<DataResponsive> DeleteBanner(BannerDelete_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var daoRes = bannerDAO.DeleteBanner(new DeleteBannerRequest
                {
                    BannerID = requestData.BannerID,
                    DeletedBy = requestData.DeletedBy
                });

                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return Task.FromResult(responseData);
        }

        public Task<DataResponsive> ToggleBannerStatus(BannerToggleStatus_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var daoRes = bannerDAO.ToggleBannerStatus(new ToggleBannerStatusRequest
                {
                    BannerID = requestData.BannerID,
                    UpdatedBy = requestData.UpdatedBy
                });

                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<BannerCategoryList_ResponseData>> GetBannerCategories(BannerCategoryList_RequestData requestData)
        {
            var response = new DataResponsive<BannerCategoryList_ResponseData>();
            try
            {
                var result = bannerDAO.GetBannerCategories(requestData.Keyword,
                    requestData.Status, requestData.PageIndex, requestData.PageSize);
                response.returnData(new BannerCategoryList_ResponseData
                {
                    TotalRecords = result.TotalRecords,
                    Categories = result.Categories.Select(x => new BannerCategoryInfo
                    {
                        CategoryID = x.CategoryID,
                        CategoryCode = x.CategoryCode,
                        CategoryName = x.CategoryName,
                        Icon = x.Icon,
                        Description = x.Description,
                        Status = x.Status,
                        DisplayOrder = x.DisplayOrder,
                        UpdatedAt = x.UpdatedAt
                    }).ToList()
                }, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                response.returnData(EResponseCode.EXCEPTION);
            }
            return Task.FromResult(response);
        }

        public Task<DataResponsive> ToggleBannerCategoryStatus(BannerCategoryAction_RequestData requestData)
        {
            var response = new DataResponsive();
            try
            {
                var result = bannerDAO.ToggleBannerCategoryStatus(requestData.CategoryID, requestData.UpdatedBy);
                response.returnData(result.ResponseCode, result.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                response.returnData(EResponseCode.EXCEPTION);
            }
            return Task.FromResult(response);
        }

        public Task<DataResponsive> DeleteBannerCategory(BannerCategoryAction_RequestData requestData)
        {
            var response = new DataResponsive();
            try
            {
                var result = bannerDAO.DeleteBannerCategory(requestData.CategoryID, requestData.UpdatedBy);
                response.returnData(result.ResponseCode, result.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                response.returnData(EResponseCode.EXCEPTION);
            }
            return Task.FromResult(response);
        }

        public async Task<DataResponsive<BannerBatchSave_ResponseData>> BatchSaveBanners(BannerBatchSave_RequestData requestData)
        {
            var response = new DataResponsive<BannerBatchSave_ResponseData>();
            if (requestData.Banners == null)
            {
                response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Danh sách banner không được để trống.");
                return response;
            }
            if (requestData.Banners.Any(x => x == null))
            {
                response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Danh sách banner chứa mục không hợp lệ.");
                return response;
            }
            if (requestData.Banners.Any(x => !IsValidBannerImage(x.ImageUrl, x.BannerType == BannerContractValues.Image)))
            {
                response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                    "Ảnh banner phải thuộc thư mục Banner trong kho nội dung HTTPS.");
                return response;
            }
            try
            {
                Dictionary<int, BannerDto>? storedBanners = null;
                foreach (var banner in requestData.Banners)
                {
                    if (IsValidPatternImage(banner.PatternImageUrl))
                    {
                        continue;
                    }
                    BannerDto? existing = null;
                    if (banner.BannerID > 0)
                    {
                        storedBanners ??= LoadBannerCategorySnapshot(requestData.CategoryCode);
                        storedBanners.TryGetValue(banner.BannerID, out existing);
                    }
                    if (existing == null ||
                        !string.Equals(existing.CategoryCode, requestData.CategoryCode, StringComparison.OrdinalIgnoreCase) ||
                        !IsUnchangedPatternImage(banner.PatternImageUrl, existing))
                    {
                        response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                            $"Ảnh họa tiết mới của banner #{banner.BannerID} phải là PNG thuộc thư mục Banner trong kho nội dung HTTPS.");
                        return response;
                    }
                }
                var rootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var bannersJson = JsonSerializer.Serialize(requestData.Banners.Select(x => new
                {
                    x.BannerID,
                    BannerName = x.BannerName,
                    Title = x.Title,
                    BannerType = x.BannerType,
                    ImageUrl = NormalizeImageUrl(x.ImageUrl, rootUrl),
                    VideoUrl = x.VideoUrl,
                    RedirectUrl = x.RedirectUrl,
                    ButtonUrl = x.ButtonUrl,
                    Slogan = x.Slogan,
                    Description = x.Description,
                    ButtonText = x.ButtonText,
                    BannerShape = x.BannerShape,
                    PatternImageUrl = NormalizeImageUrl(x.PatternImageUrl, rootUrl)
                }));
                if (mediaLifecycle != null)
                {
                    await mediaLifecycle.ProtectForSave(requestData.Banners.SelectMany(x => new[] { x.ImageUrl, x.PatternImageUrl }));
                }
                var result = bannerDAO.BatchSaveBanners(requestData.CategoryCode,
                    requestData.CategoryStatus, bannersJson, requestData.UpdatedBy);
                response.returnData(new BannerBatchSave_ResponseData { SavedCount = result.SavedCount },
                    result.ResponseCode, result.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                response.returnData(EResponseCode.EXCEPTION);
            }
            return response;
        }

        private bool IsValidBannerImage(string? url, bool required)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return !required;
            }
            var root = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
            return ContentSecurity.IsImageUrl(url, root) &&
                ContentSecurity.TryGetMediaPath(url, root, out var path) &&
                path.StartsWith("Banner/", StringComparison.Ordinal);
        }

        private bool IsValidPatternImage(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return true;
            }
            var root = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
            return ContentSecurity.IsImageUrl(url, root) &&
                ContentSecurity.TryGetMediaPath(url, root, out var path) &&
                path.StartsWith("Banner/", StringComparison.Ordinal) &&
                path.EndsWith(".png", StringComparison.OrdinalIgnoreCase);
        }

        private bool IsUnchangedPatternImage(string? url, BannerDto? existing)
        {
            if (existing == null || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                return false;
            }
            // Preserve an existing HTTPS PNG outside the current media root only when
            // it is exactly the URL returned for this record. New URLs still use CDN validation.
            var root = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
            return ContentSecurity.IsImageUrl(url, uri.GetLeftPart(UriPartial.Authority)) &&
                uri.AbsolutePath.EndsWith(".png", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(url, ImageUrlResolver.Resolve(existing.PatternImageUrl, root), StringComparison.Ordinal);
        }

        private Dictionary<int, BannerDto> LoadBannerCategorySnapshot(string categoryCode)
        {
            var banners = new List<BannerDto>();
            var pageIndex = 1;
            int totalRecords;
            do
            {
                var page = bannerDAO.GetBannerList(new GetBannerListRequest
                {
                    CategoryCode = categoryCode,
                    PageIndex = pageIndex++,
                    PageSize = 100
                });
                banners.AddRange(page.Banners);
                totalRecords = page.TotalRecords;
                if (page.Banners.Count == 0)
                {
                    break;
                }
            } while (banners.Count < totalRecords && pageIndex <= 20);

            if (banners.Count < totalRecords || banners.Count > 2000)
            {
                throw new InvalidOperationException("Không tải đủ danh sách banner để đối chiếu ảnh họa tiết hiện tại.");
            }
            return banners.ToDictionary(x => x.BannerID);
        }

        private static string? NormalizeImageUrl(string? value, string? imageRootUrl)
        {
            return string.IsNullOrWhiteSpace(value) ? null : MediaPathHelper.NormalizeStoredUrl(value, imageRootUrl);
        }

    }
}
