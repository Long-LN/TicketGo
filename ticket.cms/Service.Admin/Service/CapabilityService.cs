using APIClient.Ticket.CDN.IAPIClient;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Helper;
using Microsoft.Extensions.Options;
using Model.Admin;
using Service.Admin.Helper;
using Service.Admin.IService;

namespace Service.Admin.Service
{
    /// <summary>
    /// Nghiệp vụ quản lý năng lực và chứng chỉ: kiểm tra ảnh, link CTA, gọi DAO, xóa ảnh cũ trên S3 khi đổi hoặc xóa
    /// </summary>
    public class CapabilityService : ICapabilityService
    {
        /// <summary>
        /// Truy cập DB bảng năng lực và chứng chỉ
        /// </summary>
        private readonly ICapabilityDAO capabilityDAO;

        /// <summary>
        /// Cấu hình đường dẫn gốc của ảnh, dùng để chuẩn hóa và ghép link ảnh đại diện
        /// </summary>
        private readonly IOptionsMonitor<ImageUrlOptions> imageUrlOptionsMonitor;

        /// <summary>
        /// Gọi APIs.CDN để xóa ảnh cũ trên S3
        /// </summary>
        private readonly IMediaClient mediaClient;

        /// <summary>
        /// Nhận các thành phần cần dùng qua DI
        /// </summary>
        public CapabilityService(ICapabilityDAO capabilityDAO, IOptionsMonitor<ImageUrlOptions> imageUrlOptionsMonitor, IMediaClient mediaClient)
        {
            this.capabilityDAO = capabilityDAO;
            this.imageUrlOptionsMonitor = imageUrlOptionsMonitor;
            this.mediaClient = mediaClient;
        }

        /// <summary>
        /// Lấy danh sách năng lực có phân trang, ghép sẵn link ảnh đầy đủ để CMS hiển thị
        /// </summary>
        public Task<DataResponsive<CapabilityGetList_ResponseData>> GetListCapability(CapabilityGetList_RequestData requestData)
        {
            var responseData = new DataResponsive<CapabilityGetList_ResponseData>();
            var returnData = new CapabilityGetList_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var daoRes = capabilityDAO.GetCapabilityList(new GetCapabilityListRequest
                {
                    Keyword = string.IsNullOrWhiteSpace(requestData.Keyword) ? null : requestData.Keyword.Trim(),
                    Status = string.IsNullOrWhiteSpace(requestData.Status) ? null : requestData.Status.Trim(),
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                });

                returnData.TotalRecords = daoRes.TotalRecords;
                returnData.Capabilities = daoRes.Capabilities.Select(x => new CapabilityGeneralInfo
                {
                    CapabilityID = x.CapabilityId,
                    Position = x.Position,
                    Icon = ImageUrlResolver.Resolve(x.Icon, imageRootUrl),
                    Title = x.Title,
                    Description = x.Description,
                    LinkCta = x.LinkCta,
                    Status = x.Status,
                    CreatedDate = x.CreatedDate,
                    CreatedBy = x.CreatedBy,
                    UpdatedDate = x.UpdatedDate,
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
        /// Thêm năng lực mới; ảnh phải nằm trong thư mục Capability, link CTA chỉ nhận https:// hoặc đường dẫn bắt đầu bằng /
        /// </summary>
        public Task<DataResponsive<CapabilityInsert_ResponseData>> InsertCapability(CapabilityInsert_RequestData requestData)
        {
            var responseData = new DataResponsive<CapabilityInsert_ResponseData>();
            var returnData = new CapabilityInsert_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var icon = MediaPathHelper.NormalizeStoredUrl(requestData.Icon, imageRootUrl);
                if (!ContentSecurity.IsImageUrl(icon, imageRootUrl, allowSvg: true, allowWebp: true, folder: "Capability"))
                {
                    NLogLogger.LogWarning($"InsertCapability | Icon={requestData.Icon} | ảnh không hợp lệ hoặc không nằm trong thư mục Capability");
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Icon phải là ảnh PNG, JPG, WEBP hoặc SVG hợp lệ.");
                    return Task.FromResult(responseData);
                }

                if (!string.IsNullOrWhiteSpace(requestData.LinkCta) && !ContentSecurity.IsSafeRedirectUrl(requestData.LinkCta))
                {
                    NLogLogger.LogWarning($"InsertCapability | LinkCta={requestData.LinkCta} | link không bắt đầu bằng https:// hoặc /");
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Link CTA phải bắt đầu bằng https:// hoặc /");
                    return Task.FromResult(responseData);
                }

                var description = ContentSecurity.SanitizeHtml(requestData.Description).Trim();
                var daoRes = capabilityDAO.InsertCapability(new InsertCapabilityRequest
                {
                    Position = requestData.Position,
                    Icon = string.IsNullOrWhiteSpace(icon) ? null : icon.Trim(),
                    Title = requestData.Title,
                    Description = string.IsNullOrEmpty(description) ? null : description,
                    LinkCta = string.IsNullOrWhiteSpace(requestData.LinkCta) ? null : requestData.LinkCta.Trim(),
                    CreatedBy = requestData.CreatedBy
                });

                returnData.NewCapabilityID = daoRes.NewCapabilityID;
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
        /// Lấy chi tiết một năng lực để điền form Sửa; không có hoặc đã xóa thì trả DATA_NOT_FOUND
        /// </summary>
        public Task<DataResponsive<CapabilityGetDetail_ResponseData>> GetDetailCapability(CapabilityGetDetail_RequestData requestData)
        {
            var responseData = new DataResponsive<CapabilityGetDetail_ResponseData>();
            var returnData = new CapabilityGetDetail_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var daoRes = capabilityDAO.GetCapabilityById(new GetCapabilityByIdRequest
                {
                    CapabilityID = requestData.CapabilityID
                });

                if (daoRes.TotalRecords <= 0 || daoRes.CapabilityInfo == null)
                {
                    NLogLogger.LogWarning($"GetDetailCapability | CapabilityID={requestData.CapabilityID} | không tìm thấy hoặc đã bị xóa");
                    responseData.returnData(returnData, EResponseCode.DATA_NOT_FOUND);
                    return Task.FromResult(responseData);
                }

                returnData.CapabilityInfo = new CapabilityInfo
                {
                    CapabilityID = daoRes.CapabilityInfo.CapabilityId,
                    Position = daoRes.CapabilityInfo.Position,
                    Icon = ImageUrlResolver.Resolve(daoRes.CapabilityInfo.Icon, imageRootUrl),
                    Title = daoRes.CapabilityInfo.Title,
                    Description = daoRes.CapabilityInfo.Description,
                    LinkCta = daoRes.CapabilityInfo.LinkCta,
                    Status = daoRes.CapabilityInfo.Status,
                    CreatedDate = daoRes.CapabilityInfo.CreatedDate,
                    CreatedBy = daoRes.CapabilityInfo.CreatedBy,
                    UpdatedDate = daoRes.CapabilityInfo.UpdatedDate,
                    UpdatedBy = daoRes.CapabilityInfo.UpdatedBy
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
        /// Sửa năng lực; tiêu đề không được rỗng; nếu đổi ảnh thì xóa ảnh cũ trên S3 sau khi lưu DB thành công
        /// </summary>
        public async Task<DataResponsive> UpdateCapability(CapabilityUpdate_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                if (string.IsNullOrWhiteSpace(requestData.Title))
                {
                    NLogLogger.LogWarning($"UpdateCapability | CapabilityID={requestData.CapabilityID} | tiêu đề rỗng");
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Tiêu đề năng lực không được để trống");
                    return responseData;
                }

                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var icon = MediaPathHelper.NormalizeStoredUrl(requestData.Icon, imageRootUrl);
                if (!ContentSecurity.IsImageUrl(icon, imageRootUrl, allowSvg: true, allowWebp: true, folder: "Capability"))
                {
                    NLogLogger.LogWarning($"UpdateCapability | CapabilityID={requestData.CapabilityID} | Icon={requestData.Icon} | ảnh không hợp lệ hoặc không nằm trong thư mục Capability");
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Icon phải là ảnh PNG, JPG, WEBP hoặc SVG hợp lệ.");
                    return responseData;
                }

                if (!string.IsNullOrWhiteSpace(requestData.LinkCta) && !ContentSecurity.IsSafeRedirectUrl(requestData.LinkCta))
                {
                    NLogLogger.LogWarning($"UpdateCapability | CapabilityID={requestData.CapabilityID} | LinkCta={requestData.LinkCta} | link không bắt đầu bằng https:// hoặc /");
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Link CTA phải bắt đầu bằng https:// hoặc /");
                    return responseData;
                }

                var oldInfo = capabilityDAO.GetCapabilityById(new GetCapabilityByIdRequest
                {
                    CapabilityID = requestData.CapabilityID
                });
                var oldIcon = string.Empty;
                if (oldInfo.CapabilityInfo != null)
                {
                    oldIcon = MediaPathHelper.NormalizeStoredUrl(oldInfo.CapabilityInfo.Icon, imageRootUrl);
                }

                var description = ContentSecurity.SanitizeHtml(requestData.Description).Trim();
                var daoRes = capabilityDAO.UpdateCapability(new UpdateCapabilityRequest
                {
                    CapabilityID = requestData.CapabilityID,
                    Position = requestData.Position,
                    Icon = string.IsNullOrWhiteSpace(icon) ? null : icon.Trim(),
                    Title = requestData.Title,
                    Description = description,
                    LinkCta = string.IsNullOrWhiteSpace(requestData.LinkCta) ? string.Empty : requestData.LinkCta.Trim(),
                    UpdatedBy = requestData.UpdatedBy
                });

                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                if (daoRes.ResponseCode <= 0)
                {
                    NLogLogger.LogWarning($"UpdateCapability | CapabilityID={requestData.CapabilityID} | ResponseCode={daoRes.ResponseCode} | {daoRes.ResponseMessage}");
                    return responseData;
                }

                if (string.IsNullOrEmpty(icon))
                {
                    NLogLogger.LogInfo($"UpdateCapability | CapabilityID={requestData.CapabilityID} | không gửi ảnh mới, giữ ảnh cũ");
                    return responseData;
                }

                if (string.IsNullOrEmpty(oldIcon))
                {
                    NLogLogger.LogInfo($"UpdateCapability | CapabilityID={requestData.CapabilityID} | trước đó chưa có ảnh, không cần xóa");
                    return responseData;
                }

                if (oldIcon == icon)
                {
                    NLogLogger.LogInfo($"UpdateCapability | CapabilityID={requestData.CapabilityID} | ảnh không đổi, không xóa");
                    return responseData;
                }

                if (!ContentSecurity.IsImageUrl(oldIcon, imageRootUrl, allowSvg: true, allowWebp: true, folder: "Capability"))
                {
                    NLogLogger.LogWarning($"UpdateCapability | CapabilityID={requestData.CapabilityID} | ảnh cũ không nằm trong thư mục Capability, không xóa: {oldIcon}");
                    return responseData;
                }

                try
                {
                    var deleteRequest = new APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.DeleteObjectByFullPathRequestData
                    {
                        FullPath = oldIcon
                    };
                    var deleteResponse = await mediaClient.DeleteObject(deleteRequest);
                    NLogLogger.LogInfo($"UpdateCapability | CapabilityID={requestData.CapabilityID} | xóa ảnh cũ {oldIcon}: {deleteResponse}");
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
        /// Xóa mềm năng lực rồi xóa ảnh đại diện của năng lực đó trên S3
        /// </summary>
        public async Task<DataResponsive> DeleteCapability(CapabilityDelete_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var oldInfo = capabilityDAO.GetCapabilityById(new GetCapabilityByIdRequest
                {
                    CapabilityID = requestData.CapabilityID
                });
                var oldIcon = string.Empty;
                if (oldInfo.CapabilityInfo != null)
                {
                    oldIcon = MediaPathHelper.NormalizeStoredUrl(oldInfo.CapabilityInfo.Icon, imageRootUrl);
                }

                var daoRes = capabilityDAO.DeleteCapability(new DeleteCapabilityRequest
                {
                    CapabilityID = requestData.CapabilityID,
                    DeletedBy = requestData.DeletedBy
                });

                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                if (daoRes.ResponseCode <= 0)
                {
                    NLogLogger.LogWarning($"DeleteCapability | CapabilityID={requestData.CapabilityID} | ResponseCode={daoRes.ResponseCode} | {daoRes.ResponseMessage}");
                    return responseData;
                }

                if (string.IsNullOrEmpty(oldIcon))
                {
                    NLogLogger.LogInfo($"DeleteCapability | CapabilityID={requestData.CapabilityID} | bản ghi không có ảnh, không cần xóa ảnh");
                    return responseData;
                }

                if (!ContentSecurity.IsImageUrl(oldIcon, imageRootUrl, allowSvg: true, allowWebp: true, folder: "Capability"))
                {
                    NLogLogger.LogWarning($"DeleteCapability | CapabilityID={requestData.CapabilityID} | ảnh không nằm trong thư mục Capability, không xóa: {oldIcon}");
                    return responseData;
                }

                try
                {
                    var deleteRequest = new APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.DeleteObjectByFullPathRequestData
                    {
                        FullPath = oldIcon
                    };
                    var deleteResponse = await mediaClient.DeleteObject(deleteRequest);
                    NLogLogger.LogInfo($"DeleteCapability | CapabilityID={requestData.CapabilityID} | xóa ảnh {oldIcon}: {deleteResponse}");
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
