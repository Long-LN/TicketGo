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
    public class SponsorService : ISponsorService
    {
        private readonly ISponsorDAO sponsorDAO;
        private readonly IOptionsMonitor<ImageUrlOptions> imageUrlOptionsMonitor;

        public SponsorService(ISponsorDAO sponsorDAO, IOptionsMonitor<ImageUrlOptions> imageUrlOptionsMonitor)
        {
            this.sponsorDAO = sponsorDAO;
            this.imageUrlOptionsMonitor = imageUrlOptionsMonitor;
        }

        public Task<DataResponsive<SponsorGetList_ResponseData>> GetListSponsor(SponsorGetList_RequestData requestData)
        {
            var responseData = new DataResponsive<SponsorGetList_ResponseData>();
            var returnData = new SponsorGetList_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var daoRes = sponsorDAO.GetSponsorList(new GetSponsorListRequest
                {
                    Status = NormalizeStatus(requestData.Status),
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                });

                returnData.TotalRecords = daoRes.TotalRecords;
                returnData.Sponsors = daoRes.Sponsors.Select(x => MapGeneralInfo(x, imageRootUrl)).ToList();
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

        public Task<DataResponsive<SponsorInsert_ResponseData>> InsertSponsor(SponsorInsert_RequestData requestData)
        {
            var responseData = new DataResponsive<SponsorInsert_ResponseData>();
            var returnData = new SponsorInsert_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var logoUrl = MediaPathHelper.NormalizeStoredUrl(requestData.LogoUrl, imageRootUrl);
                if (!ContentSecurity.IsImageUrl(logoUrl, imageRootUrl))
                {
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Đường dẫn logo đối tác không hợp lệ.");
                    return Task.FromResult(responseData);
                }

                var daoRes = sponsorDAO.InsertSponsor(new InsertSponsorRequest
                {
                    SponsorName = requestData.SponsorName,
                    LogoUrl = NullIfEmpty(logoUrl),
                    DisplayOrder = requestData.DisplayOrder,
                    CreatedBy = requestData.CreatedBy
                });

                returnData.NewSponsorID = daoRes.NewSponsorID;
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

        public Task<DataResponsive<SponsorGetDetail_ResponseData>> GetDetailSponsor(SponsorGetDetail_RequestData requestData)
        {
            var responseData = new DataResponsive<SponsorGetDetail_ResponseData>();
            var returnData = new SponsorGetDetail_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var daoRes = sponsorDAO.GetSponsorById(new GetSponsorByIdRequest
                {
                    SponsorID = requestData.SponsorID
                });

                if (daoRes.TotalRecords > 0 && daoRes.SponsorInfo != null)
                {
                    returnData.SponsorInfo = MapInfo(daoRes.SponsorInfo, imageRootUrl);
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

        public Task<DataResponsive> UpdateSponsor(SponsorUpdate_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var imageRootUrl = imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
                var logoUrl = MediaPathHelper.NormalizeStoredUrl(requestData.LogoUrl, imageRootUrl);
                if (!ContentSecurity.IsImageUrl(logoUrl, imageRootUrl))
                {
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Đường dẫn logo đối tác không hợp lệ.");
                    return Task.FromResult(responseData);
                }

                var daoRes = sponsorDAO.UpdateSponsor(new UpdateSponsorRequest
                {
                    SponsorID = requestData.SponsorID,
                    SponsorName = requestData.SponsorName,
                    LogoUrl = NullIfEmpty(logoUrl),
                    DisplayOrder = requestData.DisplayOrder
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

        public Task<DataResponsive> DeleteSponsor(SponsorDelete_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var daoRes = sponsorDAO.DeleteSponsor(new DeleteSponsorRequest
                {
                    SponsorID = requestData.SponsorID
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

        private static string? NormalizeStatus(string? status)
        {
            return string.IsNullOrWhiteSpace(status) ? null : status.Trim();
        }

        private static string? NullIfEmpty(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static SponsorInfo MapInfo(SponsorDto source, string? imageRootUrl)
        {
            return new SponsorInfo
            {
                SponsorID = source.SponsorID,
                SponsorName = source.SponsorName,
                LogoUrl = ImageUrlResolver.Resolve(source.LogoUrl, imageRootUrl),
                DisplayOrder = source.DisplayOrder,
                Status = source.Status,
                CreatedAt = source.CreatedAt,
                CreatedBy = source.CreatedBy,
                UpdatedAt = source.UpdatedAt
            };
        }

        private static SponsorGeneralInfo MapGeneralInfo(SponsorDto source, string? imageRootUrl)
        {
            return new SponsorGeneralInfo
            {
                SponsorID = source.SponsorID,
                SponsorName = source.SponsorName,
                LogoUrl = ImageUrlResolver.Resolve(source.LogoUrl, imageRootUrl),
                DisplayOrder = source.DisplayOrder,
                Status = source.Status,
                CreatedAt = source.CreatedAt,
                CreatedBy = source.CreatedBy,
                UpdatedAt = source.UpdatedAt
            };
        }
    }
}
