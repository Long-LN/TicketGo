using APIClient.Ticket.CDN.IAPIClient;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Helper;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Configuration;
using Model.Admin;
using Service.Admin.Helper;
using Service.Admin.IService;

namespace Service.Admin.Service
{
    /// <summary>
    /// Nghiệp vụ đối tác tiêu biểu; local giữ logo đã lưu vì nội dung khác có thể dùng chung.
    /// </summary>
    public class SitePartnerService : ISitePartnerService
    {
        /// <summary>
        /// Truy cập DB bảng đối tác tiêu biểu
        /// </summary>
        private readonly ISitePartnerDAO sitePartnerDAO;

        /// <summary>
        /// Cấu hình đường dẫn gốc của ảnh, dùng để chuẩn hóa và ghép link logo
        /// </summary>
        private readonly IOptionsMonitor<ImageUrlOptions> imageUrlOptionsMonitor;

        /// <summary>
        /// Gọi APIs.CDN để xóa logo cũ trên S3
        /// </summary>
        private readonly IMediaClient mediaClient;

        /// <summary>
        /// Nhận các thành phần cần dùng qua DI
        /// </summary>
        public SitePartnerService(ISitePartnerDAO sitePartnerDAO, IOptionsMonitor<ImageUrlOptions> imageUrlOptionsMonitor, IMediaClient mediaClient)
        {
            this.sitePartnerDAO = sitePartnerDAO;
            this.imageUrlOptionsMonitor = imageUrlOptionsMonitor;
            this.mediaClient = mediaClient;
        }

        /// <summary>
        /// Lấy danh sách đối tác có phân trang, ghép sẵn link logo đầy đủ để CMS hiển thị
        /// </summary>
        public Task<DataResponsive<SitePartnerGetList_ResponseData>> GetListSitePartner(SitePartnerGetList_RequestData requestData)
        {
            var responseData = new DataResponsive<SitePartnerGetList_ResponseData>();
            var returnData = new SitePartnerGetList_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var daoRes = sitePartnerDAO.GetSitePartnerList(new GetSitePartnerListRequest
                {
                    Keyword = string.IsNullOrWhiteSpace(requestData.Keyword) ? null : requestData.Keyword.Trim(),
                    Status = string.IsNullOrWhiteSpace(requestData.Status) ? null : requestData.Status.Trim(),
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                });

                if (daoRes.ResponseCode <= 0)
                {
                    NLogLogger.LogWarning($"GetListSitePartner | ResponseCode={daoRes.ResponseCode} | {daoRes.ResponseMessage}");
                    responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                    return Task.FromResult(responseData);
                }

                returnData.TotalRecords = daoRes.TotalRecords;
                returnData.SitePartners = daoRes.SitePartners.Select(x => new SitePartnerGeneralInfo
                {
                    PartnerID = x.PartnerID,
                    PartnerName = x.PartnerName,
                    LogoUrl = ImageUrlResolver.Resolve(x.LogoUrl, imageRootUrl),
                    WebsiteUrl = x.WebsiteUrl,
                    DisplayOrder = x.DisplayOrder,
                    Status = x.Status,
                    CreatedAt = x.CreatedAt,
                    CreatedBy = x.CreatedBy,
                    UpdatedAt = x.UpdatedAt,
                    UpdatedBy = x.UpdatedBy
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

        /// <summary>
        /// Thêm đối tác mới; logo phải là ảnh hợp lệ nằm trong thư mục SitePartner trên S3
        /// </summary>
        public Task<DataResponsive<SitePartnerInsert_ResponseData>> InsertSitePartner(SitePartnerInsert_RequestData requestData)
        {
            var responseData = new DataResponsive<SitePartnerInsert_ResponseData>();
            var returnData = new SitePartnerInsert_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var logoUrl = MediaPathHelper.NormalizeStoredUrl(requestData.LogoUrl, imageRootUrl);
                if (!ContentSecurity.IsImageUrl(logoUrl, imageRootUrl, allowSvg: true, allowWebp: true, folder: "SitePartner"))
                {
                    NLogLogger.LogWarning($"InsertSitePartner | LogoUrl={requestData.LogoUrl} | logo không phải ảnh hợp lệ trong thư mục SitePartner");
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Đường dẫn logo đối tác không hợp lệ.");
                    return Task.FromResult(responseData);
                }

                var daoRes = sitePartnerDAO.InsertSitePartner(new InsertSitePartnerRequest
                {
                    PartnerName = requestData.PartnerName,
                    LogoUrl = string.IsNullOrWhiteSpace(logoUrl) ? null : logoUrl.Trim(),
                    WebsiteUrl = string.IsNullOrWhiteSpace(requestData.WebsiteUrl) ? null : requestData.WebsiteUrl.Trim(),
                    DisplayOrder = requestData.DisplayOrder,
                    CreatedBy = requestData.CreatedBy
                });

                returnData.NewPartnerID = daoRes.NewPartnerID;
                responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return Task.FromResult(responseData);
        }

        /// <summary>
        /// Lấy chi tiết một đối tác để điền form Sửa; không có hoặc đã xóa thì trả DATA_NOT_FOUND
        /// </summary>
        public Task<DataResponsive<SitePartnerGetDetail_ResponseData>> GetDetailSitePartner(SitePartnerGetDetail_RequestData requestData)
        {
            var responseData = new DataResponsive<SitePartnerGetDetail_ResponseData>();
            var returnData = new SitePartnerGetDetail_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var daoRes = sitePartnerDAO.GetSitePartnerById(new GetSitePartnerByIdRequest
                {
                    PartnerID = requestData.PartnerID
                });

                if (daoRes.ResponseCode <= 0)
                {
                    NLogLogger.LogWarning($"GetDetailSitePartner | PartnerID={requestData.PartnerID} | ResponseCode={daoRes.ResponseCode} | {daoRes.ResponseMessage}");
                    responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                    return Task.FromResult(responseData);
                }

                if (daoRes.TotalRecords <= 0 || daoRes.SitePartnerInfo == null)
                {
                    NLogLogger.LogWarning($"GetDetailSitePartner | PartnerID={requestData.PartnerID} | không tìm thấy hoặc đã bị xóa");
                    responseData.returnData(returnData, EResponseCode.DATA_NOT_FOUND);
                    return Task.FromResult(responseData);
                }

                returnData.SitePartnerInfo = new SitePartnerInfo
                {
                    PartnerID = daoRes.SitePartnerInfo.PartnerID,
                    PartnerName = daoRes.SitePartnerInfo.PartnerName,
                    LogoUrl = ImageUrlResolver.Resolve(daoRes.SitePartnerInfo.LogoUrl, imageRootUrl),
                    WebsiteUrl = daoRes.SitePartnerInfo.WebsiteUrl,
                    DisplayOrder = daoRes.SitePartnerInfo.DisplayOrder,
                    Status = daoRes.SitePartnerInfo.Status,
                    CreatedAt = daoRes.SitePartnerInfo.CreatedAt,
                    CreatedBy = daoRes.SitePartnerInfo.CreatedBy,
                    UpdatedAt = daoRes.SitePartnerInfo.UpdatedAt,
                    UpdatedBy = daoRes.SitePartnerInfo.UpdatedBy
                };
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

        /// <summary>
        /// Sửa đối tác; local giữ logo cũ, các môi trường khác giữ cleanup sau khi lưu thành công.
        /// </summary>
        public async Task<DataResponsive> UpdateSitePartner(SitePartnerUpdate_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var logoUrl = MediaPathHelper.NormalizeStoredUrl(requestData.LogoUrl, imageRootUrl);
                if (!ContentSecurity.IsImageUrl(logoUrl, imageRootUrl, allowSvg: true, allowWebp: true, folder: "SitePartner"))
                {
                    NLogLogger.LogWarning($"UpdateSitePartner | PartnerID={requestData.PartnerID} | LogoUrl={requestData.LogoUrl} | logo không phải ảnh hợp lệ trong thư mục SitePartner");
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Đường dẫn logo đối tác không hợp lệ.");
                    return responseData;
                }

                var oldInfo = sitePartnerDAO.GetSitePartnerById(new GetSitePartnerByIdRequest
                {
                    PartnerID = requestData.PartnerID
                });
                var oldLogoUrl = string.Empty;
                if (oldInfo.SitePartnerInfo != null)
                {
                    oldLogoUrl = MediaPathHelper.NormalizeStoredUrl(oldInfo.SitePartnerInfo.LogoUrl, imageRootUrl);
                }

                var daoRes = sitePartnerDAO.UpdateSitePartner(new UpdateSitePartnerRequest
                {
                    PartnerID = requestData.PartnerID,
                    PartnerName = requestData.PartnerName,
                    LogoUrl = string.IsNullOrWhiteSpace(logoUrl) ? null : logoUrl.Trim(),
                    WebsiteUrl = string.IsNullOrWhiteSpace(requestData.WebsiteUrl) ? null : requestData.WebsiteUrl.Trim(),
                    DisplayOrder = requestData.DisplayOrder,
                    UpdatedBy = requestData.UpdatedBy
                });

                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                if (daoRes.ResponseCode <= 0)
                {
                    NLogLogger.LogWarning($"UpdateSitePartner | PartnerID={requestData.PartnerID} | ResponseCode={daoRes.ResponseCode} | {daoRes.ResponseMessage}");
                    return responseData;
                }

                if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
                {
                    return responseData;
                }

                if (string.IsNullOrEmpty(logoUrl))
                {
                    NLogLogger.LogInfo($"UpdateSitePartner | PartnerID={requestData.PartnerID} | không gửi logo mới, giữ logo cũ");
                    return responseData;
                }

                if (string.IsNullOrEmpty(oldLogoUrl))
                {
                    NLogLogger.LogInfo($"UpdateSitePartner | PartnerID={requestData.PartnerID} | trước đó chưa có logo, không cần xóa");
                    return responseData;
                }

                if (oldLogoUrl == logoUrl)
                {
                    NLogLogger.LogInfo($"UpdateSitePartner | PartnerID={requestData.PartnerID} | logo không đổi, không xóa");
                    return responseData;
                }

                if (!ContentSecurity.IsImageUrl(oldLogoUrl, imageRootUrl, allowSvg: true, allowWebp: true, folder: "SitePartner"))
                {
                    NLogLogger.LogWarning($"UpdateSitePartner | PartnerID={requestData.PartnerID} | logo cũ không nằm trong thư mục SitePartner, không xóa: {oldLogoUrl}");
                    return responseData;
                }

                try
                {
                    var deleteRequest = new APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.DeleteObjectByFullPathRequestData
                    {
                        FullPath = oldLogoUrl
                    };
                    var deleteResponse = await mediaClient.DeleteObject(deleteRequest);
                    NLogLogger.LogInfo($"UpdateSitePartner | PartnerID={requestData.PartnerID} | xóa logo cũ {oldLogoUrl}: {deleteResponse}");
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return responseData;
        }

        /// <summary>
        /// Xóa mềm đối tác; local giữ object logo đã lưu để bảo vệ tham chiếu dùng chung.
        /// </summary>
        public async Task<DataResponsive> DeleteSitePartner(SitePartnerDelete_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var oldInfo = sitePartnerDAO.GetSitePartnerById(new GetSitePartnerByIdRequest
                {
                    PartnerID = requestData.PartnerID
                });
                var oldLogoUrl = string.Empty;
                if (oldInfo.SitePartnerInfo != null)
                {
                    oldLogoUrl = MediaPathHelper.NormalizeStoredUrl(oldInfo.SitePartnerInfo.LogoUrl, imageRootUrl);
                }

                var daoRes = sitePartnerDAO.DeleteSitePartner(new DeleteSitePartnerRequest
                {
                    PartnerID = requestData.PartnerID,
                    DeletedBy = requestData.DeletedBy
                });

                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                if (daoRes.ResponseCode <= 0)
                {
                    NLogLogger.LogWarning($"DeleteSitePartner | PartnerID={requestData.PartnerID} | ResponseCode={daoRes.ResponseCode} | {daoRes.ResponseMessage}");
                    return responseData;
                }

                if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
                {
                    return responseData;
                }

                if (string.IsNullOrEmpty(oldLogoUrl))
                {
                    NLogLogger.LogInfo($"DeleteSitePartner | PartnerID={requestData.PartnerID} | bản ghi không có logo, không cần xóa ảnh");
                    return responseData;
                }

                if (!ContentSecurity.IsImageUrl(oldLogoUrl, imageRootUrl, allowSvg: true, allowWebp: true, folder: "SitePartner"))
                {
                    NLogLogger.LogWarning($"DeleteSitePartner | PartnerID={requestData.PartnerID} | logo không nằm trong thư mục SitePartner, không xóa: {oldLogoUrl}");
                    return responseData;
                }

                try
                {
                    var deleteRequest = new APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.DeleteObjectByFullPathRequestData
                    {
                        FullPath = oldLogoUrl
                    };
                    var deleteResponse = await mediaClient.DeleteObject(deleteRequest);
                    NLogLogger.LogInfo($"DeleteSitePartner | PartnerID={requestData.PartnerID} | xóa logo {oldLogoUrl}: {deleteResponse}");
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return responseData;
        }
    }
}
