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
    public class StaffService : IStaffService
    {
        private readonly IStaffDAO staffDAO;
        private readonly IOptionsMonitor<ImageUrlOptions> imageUrlOptionsMonitor;
        /// <summary>
        /// Gọi APIs.CDN để xóa ảnh đại diện cũ trên S3
        /// </summary>
        private readonly IMediaClient mediaClient;

        /// <summary>
        /// Nhận các thành phần cần dùng qua DI
        /// </summary>
        public StaffService(IStaffDAO staffDAO, IOptionsMonitor<ImageUrlOptions> imageUrlOptionsMonitor, IMediaClient mediaClient)
        {
            this.staffDAO = staffDAO;
            this.imageUrlOptionsMonitor = imageUrlOptionsMonitor;
            this.mediaClient = mediaClient;
        }

        /// <summary>
        /// Lấy danh sách nhân sự có phân trang, ghép sẵn link ảnh đầy đủ để CMS hiển thị
        /// </summary>
        public Task<DataResponsive<StaffGetList_ResponseData>> GetListStaff(StaffGetList_RequestData requestData)
        {
            var responseData = new DataResponsive<StaffGetList_ResponseData>();
            var returnData = new StaffGetList_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var daoRes = staffDAO.GetStaffList(new GetStaffListRequest
                {
                    Keyword = string.IsNullOrWhiteSpace(requestData.Keyword) ? null : requestData.Keyword.Trim(),
                    Status = NormalizeStatus(requestData.Status),
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                });

                if (daoRes.ResponseCode <= 0)
                {
                    NLogLogger.LogWarning($"GetListStaff | ResponseCode={daoRes.ResponseCode} | {daoRes.ResponseMessage}");
                    responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                    return Task.FromResult(responseData);
                }

                returnData.TotalRecords = daoRes.TotalRecords;
                returnData.Staffs = daoRes.Staffs.Select(x => MapGeneralInfo(x, imageRootUrl)).ToList();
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
        /// Thêm nhân sự mới; ảnh (nếu có) phải nằm trong thư mục Staff, tiểu sử được lọc HTML nguy hiểm
        /// </summary>
        public Task<DataResponsive<StaffInsert_ResponseData>> InsertStaff(StaffInsert_RequestData requestData)
        {
            var responseData = new DataResponsive<StaffInsert_ResponseData>();
            var returnData = new StaffInsert_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var avatarUrl = MediaPathHelper.NormalizeStoredUrl(requestData.AvatarUrl, imageRootUrl);
                if (!ContentSecurity.IsImageUrl(avatarUrl, imageRootUrl, allowSvg: true, allowWebp: true, folder: "Staff"))
                {
                    NLogLogger.LogWarning($"InsertStaff | AvatarUrl={requestData.AvatarUrl} | ảnh không phải ảnh hợp lệ trong thư mục Staff");
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Đường dẫn ảnh đại diện không hợp lệ.");
                    return Task.FromResult(responseData);
                }

                var description = ContentSecurity.SanitizeHtml(requestData.Description).Trim();
                var daoRes = staffDAO.InsertStaff(new InsertStaffRequest
                {
                    FullName = requestData.FullName,
                    Title = requestData.Title,
                    DisplayOrder = requestData.DisplayOrder,
                    AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl.Trim(),
                    Description = string.IsNullOrEmpty(description) ? null : description,
                    CreatedBy = requestData.CreatedBy
                });

                returnData.NewStaffID = daoRes.NewStaffID;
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
        /// Lấy chi tiết một nhân sự để điền form Sửa; không có hoặc đã xóa thì trả DATA_NOT_FOUND
        /// </summary>
        public Task<DataResponsive<StaffGetDetail_ResponseData>> GetDetailStaff(StaffGetDetail_RequestData requestData)
        {
            var responseData = new DataResponsive<StaffGetDetail_ResponseData>();
            var returnData = new StaffGetDetail_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var daoRes = staffDAO.GetStaffById(new GetStaffByIdRequest
                {
                    StaffID = requestData.StaffID
                });

                if (daoRes.ResponseCode <= 0)
                {
                    NLogLogger.LogWarning($"GetDetailStaff | StaffID={requestData.StaffID} | ResponseCode={daoRes.ResponseCode} | {daoRes.ResponseMessage}");
                    responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                    return Task.FromResult(responseData);
                }

                if (daoRes.TotalRecords <= 0 || daoRes.StaffInfo == null)
                {
                    NLogLogger.LogWarning($"GetDetailStaff | StaffID={requestData.StaffID} | không tìm thấy hoặc đã bị xóa");
                    responseData.returnData(returnData, EResponseCode.DATA_NOT_FOUND);
                    return Task.FromResult(responseData);
                }

                returnData.StaffInfo = MapInfo(daoRes.StaffInfo, imageRootUrl);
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
        /// Sửa nhân sự; nếu đổi ảnh thì xóa ảnh cũ trên S3 sau khi lưu DB thành công
        /// </summary>
        public async Task<DataResponsive> UpdateStaff(StaffUpdate_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var avatarUrl = MediaPathHelper.NormalizeStoredUrl(requestData.AvatarUrl, imageRootUrl);
                if (!ContentSecurity.IsImageUrl(avatarUrl, imageRootUrl, allowSvg: true, allowWebp: true, folder: "Staff"))
                {
                    NLogLogger.LogWarning($"UpdateStaff | StaffID={requestData.StaffID} | AvatarUrl={requestData.AvatarUrl} | ảnh không phải ảnh hợp lệ trong thư mục Staff");
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Đường dẫn ảnh đại diện không hợp lệ.");
                    return responseData;
                }

                var oldInfo = staffDAO.GetStaffById(new GetStaffByIdRequest
                {
                    StaffID = requestData.StaffID
                });
                var oldAvatarUrl = string.Empty;
                if (oldInfo.StaffInfo != null)
                {
                    oldAvatarUrl = MediaPathHelper.NormalizeStoredUrl(oldInfo.StaffInfo.AvatarUrl, imageRootUrl);
                }

                var description = ContentSecurity.SanitizeHtml(requestData.Description).Trim();
                var daoRes = staffDAO.UpdateStaff(new UpdateStaffRequest
                {
                    StaffID = requestData.StaffID,
                    FullName = requestData.FullName,
                    Title = requestData.Title,
                    DisplayOrder = requestData.DisplayOrder,
                    AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl.Trim(),
                    Description = description,
                    UpdatedBy = requestData.UpdatedBy
                });

                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                if (daoRes.ResponseCode <= 0)
                {
                    NLogLogger.LogWarning($"UpdateStaff | StaffID={requestData.StaffID} | ResponseCode={daoRes.ResponseCode} | {daoRes.ResponseMessage}");
                    return responseData;
                }

                if (string.IsNullOrEmpty(avatarUrl))
                {
                    NLogLogger.LogInfo($"UpdateStaff | StaffID={requestData.StaffID} | không gửi ảnh mới, giữ ảnh cũ");
                    return responseData;
                }

                if (string.IsNullOrEmpty(oldAvatarUrl))
                {
                    NLogLogger.LogInfo($"UpdateStaff | StaffID={requestData.StaffID} | trước đó chưa có ảnh, không cần xóa");
                    return responseData;
                }

                if (oldAvatarUrl == avatarUrl)
                {
                    NLogLogger.LogInfo($"UpdateStaff | StaffID={requestData.StaffID} | ảnh không đổi, không xóa");
                    return responseData;
                }

                if (!ContentSecurity.IsImageUrl(oldAvatarUrl, imageRootUrl, allowSvg: true, allowWebp: true, folder: "Staff"))
                {
                    NLogLogger.LogWarning($"UpdateStaff | StaffID={requestData.StaffID} | ảnh cũ không nằm trong thư mục Staff, không xóa: {oldAvatarUrl}");
                    return responseData;
                }

                try
                {
                    var deleteRequest = new APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.DeleteObjectByFullPathRequestData
                    {
                        FullPath = oldAvatarUrl
                    };
                    var deleteResponse = await mediaClient.DeleteObject(deleteRequest);
                    NLogLogger.LogInfo($"UpdateStaff | StaffID={requestData.StaffID} | xóa ảnh cũ {oldAvatarUrl}: {deleteResponse}");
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
        /// Xóa mềm nhân sự rồi xóa ảnh đại diện của nhân sự đó trên S3
        /// </summary>
        public async Task<DataResponsive> DeleteStaff(StaffDelete_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var oldInfo = staffDAO.GetStaffById(new GetStaffByIdRequest
                {
                    StaffID = requestData.StaffID
                });
                var oldAvatarUrl = string.Empty;
                if (oldInfo.StaffInfo != null)
                {
                    oldAvatarUrl = MediaPathHelper.NormalizeStoredUrl(oldInfo.StaffInfo.AvatarUrl, imageRootUrl);
                }

                var daoRes = staffDAO.DeleteStaff(new DeleteStaffRequest
                {
                    StaffID = requestData.StaffID,
                    DeletedBy = requestData.DeletedBy
                });

                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                if (daoRes.ResponseCode <= 0)
                {
                    NLogLogger.LogWarning($"DeleteStaff | StaffID={requestData.StaffID} | ResponseCode={daoRes.ResponseCode} | {daoRes.ResponseMessage}");
                    return responseData;
                }

                if (string.IsNullOrEmpty(oldAvatarUrl))
                {
                    NLogLogger.LogInfo($"DeleteStaff | StaffID={requestData.StaffID} | bản ghi không có ảnh, không cần xóa ảnh");
                    return responseData;
                }

                if (!ContentSecurity.IsImageUrl(oldAvatarUrl, imageRootUrl, allowSvg: true, allowWebp: true, folder: "Staff"))
                {
                    NLogLogger.LogWarning($"DeleteStaff | StaffID={requestData.StaffID} | ảnh không nằm trong thư mục Staff, không xóa: {oldAvatarUrl}");
                    return responseData;
                }

                try
                {
                    var deleteRequest = new APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.DeleteObjectByFullPathRequestData
                    {
                        FullPath = oldAvatarUrl
                    };
                    var deleteResponse = await mediaClient.DeleteObject(deleteRequest);
                    NLogLogger.LogInfo($"DeleteStaff | StaffID={requestData.StaffID} | xóa ảnh {oldAvatarUrl}: {deleteResponse}");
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

        private static string? NormalizeStatus(string? status)
        {
            return string.IsNullOrWhiteSpace(status) ? null : status.Trim();
        }

        private static StaffInfo MapInfo(StaffDto source, string? imageRootUrl)
        {
            return new StaffInfo
            {
                StaffID = source.StaffID,
                FullName = source.FullName,
                Title = source.Title,
                DisplayOrder = source.DisplayOrder,
                AvatarUrl = ImageUrlResolver.Resolve(source.AvatarUrl, imageRootUrl),
                Description = source.Description,
                Status = source.Status,
                CreatedAt = source.CreatedAt,
                CreatedBy = source.CreatedBy,
                UpdatedAt = source.UpdatedAt
            };
        }

        private static StaffGeneralInfo MapGeneralInfo(StaffDto source, string? imageRootUrl)
        {
            return new StaffGeneralInfo
            {
                StaffID = source.StaffID,
                FullName = source.FullName,
                Title = source.Title,
                DisplayOrder = source.DisplayOrder,
                AvatarUrl = ImageUrlResolver.Resolve(source.AvatarUrl, imageRootUrl),
                Description = source.Description,
                Status = source.Status,
                CreatedAt = source.CreatedAt,
                CreatedBy = source.CreatedBy,
                UpdatedAt = source.UpdatedAt
            };
        }
    }
}
