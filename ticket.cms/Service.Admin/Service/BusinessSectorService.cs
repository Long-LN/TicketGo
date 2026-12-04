using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Helper;
using Microsoft.Extensions.Options;
using Model.Admin;
using Service.Admin.Helper;
using Service.Admin.IService;

namespace Service.Admin.Service;

public sealed class BusinessSectorService : IBusinessSectorService
{
    private readonly IBusinessSectorDAO dao;
    private readonly IOptionsMonitor<ImageUrlOptions> imageUrlOptions;
    private readonly IContentMediaService? mediaLifecycle;

    public BusinessSectorService(IBusinessSectorDAO dao, IOptionsMonitor<ImageUrlOptions> imageUrlOptions, IContentMediaService? mediaLifecycle = null)
    {
        this.dao = dao;
        this.imageUrlOptions = imageUrlOptions;
        this.mediaLifecycle = mediaLifecycle;
    }

    public Task<DataResponsive<BusinessSectorGetList_ResponseData>> GetList(BusinessSectorGetList_RequestData request)
    {
        var response = new DataResponsive<BusinessSectorGetList_ResponseData>();
        try
        {
            var result = dao.GetList(new BusinessSectorListRequest
            {
                Keyword = request.Keyword,
                Status = Filter(request.Status),
                PageIndex = request.PageIndex,
                PageSize = request.PageSize
            });
            response.returnData(new BusinessSectorGetList_ResponseData
            {
                TotalRecords = result.TotalRecords,
                Sectors = result.Sectors.Select(Map).ToList()
            }, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            response.returnData(EResponseCode.EXCEPTION);
        }
        return Task.FromResult(response);
    }

    public Task<DataResponsive<BusinessSectorGetById_ResponseData>> GetById(BusinessSectorGetById_RequestData request)
    {
        var response = new DataResponsive<BusinessSectorGetById_ResponseData>();
        try
        {
            var result = dao.GetById(request.SectorId);
            if (result == null)
            {
                response.returnData(EResponseCode.DATA_NOT_FOUND);
                return Task.FromResult(response);
            }
            response.returnData(new BusinessSectorGetById_ResponseData { SectorInfo = Map(result) }, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            response.returnData(EResponseCode.EXCEPTION);
        }
        return Task.FromResult(response);
    }

    public async Task<DataResponsive<BusinessSectorInsert_ResponseData>> Insert(BusinessSectorInsert_RequestData request, string auditUser)
    {
        var response = new DataResponsive<BusinessSectorInsert_ResponseData>();
        if (!IsValidIcon(request.Icon))
        {
            response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Icon phải là ảnh đã tải lên thư mục lĩnh vực hoạt động.");
            return response;
        }
        try
        {
            if (mediaLifecycle != null)
            {
                await mediaLifecycle.ProtectForSave(new[] { request.Icon });
            }
            var result = dao.Insert(SaveRequest(request, auditUser));
            response.returnData(new BusinessSectorInsert_ResponseData { NewSectorId = result.NewSectorId },
                result.ResponseCode, result.ResponseMessage);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            response.returnData(EResponseCode.EXCEPTION);
        }
        return response;
    }

    public async Task<DataResponsive> Update(BusinessSectorUpdate_RequestData request, string auditUser)
    {
        var response = new DataResponsive();
        if (!IsValidIcon(request.Icon))
        {
            response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Icon phải là ảnh đã tải lên thư mục lĩnh vực hoạt động.");
            return response;
        }
        try
        {
            var save = SaveRequest(request, auditUser);
            save.SectorId = request.SectorId;
            if (mediaLifecycle != null)
            {
                await mediaLifecycle.ProtectForSave(new[] { request.Icon });
            }
            var result = dao.Update(save);
            response.returnData(result.ResponseCode, result.ResponseMessage);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            response.returnData(EResponseCode.EXCEPTION);
        }
        return response;
    }

    public Task<DataResponsive> Delete(BusinessSectorDelete_RequestData request, string auditUser)
    {
        var response = new DataResponsive();
        try
        {
            var result = dao.Delete(request.SectorId, auditUser);
            response.returnData(result.ResponseCode, result.ResponseMessage);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            response.returnData(EResponseCode.EXCEPTION);
        }
        return Task.FromResult(response);
    }

    private static BusinessSectorSaveRequest SaveRequest(BusinessSectorSave_RequestData request, string auditUser)
    {
        return new BusinessSectorSaveRequest
        {
            Position = request.Position,
            Icon = request.Icon,
            Title = request.Title,
            Description = request.Description,
            LinkCta = request.LinkCta,
            AuditUser = auditUser
        };
    }

    private bool IsValidIcon(string? icon)
    {
        if (string.IsNullOrWhiteSpace(icon))
        {
            return true;
        }
        var root = imageUrlOptions.CurrentValue.ImageRootUrl;
        return ContentSecurity.IsImageUrl(icon, root) &&
            ContentSecurity.TryGetMediaPath(icon, root, out var path) &&
            path.StartsWith("BusinessSector/", StringComparison.Ordinal);
    }

    private BusinessSectorInfo Map(BusinessSectorDto value)
    {
        return new BusinessSectorInfo
        {
            SectorId = value.SectorId,
            Position = value.Position,
            Icon = ImageUrlResolver.Resolve(value.Icon, imageUrlOptions.CurrentValue.ImageRootUrl),
            Title = value.Title,
            Description = value.Description,
            LinkCta = value.LinkCta,
            Status = value.Status,
            CreatedDate = value.CreatedDate,
            CreatedBy = value.CreatedBy,
            UpdatedDate = value.UpdatedDate,
            UpdatedBy = value.UpdatedBy
        };
    }

    private static string? Filter(string? value)
    {
        return string.Equals(value, "ALL") ? null : value;
    }
}
