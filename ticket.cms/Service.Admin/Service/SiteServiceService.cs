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

public sealed class SiteServiceService : ISiteServiceService
{
    private readonly ISiteServiceDAO dao;
    private readonly IOptionsMonitor<ImageUrlOptions> imageUrlOptions;
    private readonly IContentMediaService? mediaLifecycle;

    public SiteServiceService(ISiteServiceDAO dao, IOptionsMonitor<ImageUrlOptions> imageUrlOptions, IContentMediaService? mediaLifecycle = null)
    {
        this.dao = dao;
        this.imageUrlOptions = imageUrlOptions;
        this.mediaLifecycle = mediaLifecycle;
    }

    public Task<DataResponsive<SiteServiceGetList_ResponseData>> GetList(SiteServiceGetList_RequestData request)
    {
        var response = new DataResponsive<SiteServiceGetList_ResponseData>();
        try
        {
            var result = dao.GetList(new SiteServiceListRequest
            {
                Keyword = request.Keyword,
                ActionType = Filter(request.ActionType),
                Status = Filter(request.Status),
                PageIndex = request.PageIndex,
                PageSize = request.PageSize
            });
            response.returnData(new SiteServiceGetList_ResponseData
            {
                TotalRecords = result.TotalRecords,
                Services = result.Services.Select(Map).ToList()
            }, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            response.returnData(EResponseCode.EXCEPTION);
        }
        return Task.FromResult(response);
    }

    public Task<DataResponsive<SiteServiceGetById_ResponseData>> GetById(SiteServiceGetById_RequestData request)
    {
        var response = new DataResponsive<SiteServiceGetById_ResponseData>();
        try
        {
            var result = dao.GetById(request.ServiceId);
            if (result == null)
            {
                response.returnData(EResponseCode.DATA_NOT_FOUND);
                return Task.FromResult(response);
            }
            response.returnData(new SiteServiceGetById_ResponseData { ServiceInfo = Map(result) }, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            response.returnData(EResponseCode.EXCEPTION);
        }
        return Task.FromResult(response);
    }

    public async Task<DataResponsive<SiteServiceInsert_ResponseData>> Insert(SiteServiceInsert_RequestData request, string auditUser)
    {
        var response = new DataResponsive<SiteServiceInsert_ResponseData>();
        if (!IsValidIcon(request.Icon))
        {
            response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Icon phải là ảnh đã tải lên thư mục dịch vụ.");
            return response;
        }
        try
        {
            if (mediaLifecycle != null)
            {
                await mediaLifecycle.ProtectForSave(new[] { request.Icon });
            }
            var result = dao.Insert(SaveRequest(request, auditUser));
            response.returnData(new SiteServiceInsert_ResponseData { NewServiceId = result.NewServiceId },
                result.ResponseCode, result.ResponseMessage);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            response.returnData(EResponseCode.EXCEPTION);
        }
        return response;
    }

    public async Task<DataResponsive> Update(SiteServiceUpdate_RequestData request, string auditUser)
    {
        var response = new DataResponsive();
        if (!IsValidIcon(request.Icon))
        {
            response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Icon phải là ảnh đã tải lên thư mục dịch vụ.");
            return response;
        }
        try
        {
            var save = SaveRequest(request, auditUser);
            save.ServiceId = request.ServiceId;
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

    public Task<DataResponsive> Delete(SiteServiceDelete_RequestData request, string auditUser)
    {
        var response = new DataResponsive();
        try
        {
            var result = dao.Delete(request.ServiceId, auditUser);
            response.returnData(result.ResponseCode, result.ResponseMessage);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            response.returnData(EResponseCode.EXCEPTION);
        }
        return Task.FromResult(response);
    }

    public Task<DataResponsive> BatchReorder(SiteServiceBatchReorder_RequestData request, string auditUser)
    {
        var response = new DataResponsive();
        try
        {
            var items = request.Items.Select(x => new SiteServiceReorderRequest
            {
                ServiceId = x.ServiceId,
                Position = x.Position
            }).ToList();
            var result = dao.BatchReorder(items, auditUser);
            response.returnData(result.ResponseCode, result.ResponseMessage);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            response.returnData(EResponseCode.EXCEPTION);
        }
        return Task.FromResult(response);
    }

    private static SiteServiceSaveRequest SaveRequest(SiteServiceSave_RequestData request, string auditUser)
    {
        return new SiteServiceSaveRequest
        {
            Icon = request.Icon,
            Title = request.Title,
            Description = request.Description,
            Content = request.Content,
            DetailContent = request.DetailContent == null ? null : ContentSecurity.SanitizeHtml(request.DetailContent),
            LinkCta = request.LinkCta,
            Hotline = request.Hotline,
            Zalo = request.Zalo,
            HasRegister = request.HasRegister,
            ActionType = request.ActionType,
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
            path.StartsWith("SiteService/", StringComparison.Ordinal);
    }

    private SiteServiceInfo Map(SiteServiceDto value)
    {
        return new SiteServiceInfo
        {
            ServiceId = value.ServiceId,
            Position = value.Position,
            Icon = ImageUrlResolver.Resolve(value.Icon, imageUrlOptions.CurrentValue.ImageRootUrl),
            Title = value.Title,
            Description = value.Description,
            Content = value.Content,
            DetailContent = value.DetailContent == null ? null : ContentSecurity.SanitizeHtml(value.DetailContent),
            LinkCta = value.LinkCta,
            Hotline = value.Hotline,
            Zalo = value.Zalo,
            HasRegister = value.HasRegister,
            ActionType = value.ActionType,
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
