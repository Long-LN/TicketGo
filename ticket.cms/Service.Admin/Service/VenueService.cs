using System;
using System.Collections.Generic;
using System.Linq;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.Admin;
using Microsoft.Extensions.Configuration;
using Service.Admin.IService;
namespace Service.Admin.Service;

public class VenueService : IVenueService
{
    private readonly IVenueDAO dao;
    public VenueService(IVenueDAO dao) { this.dao = dao; }
    private static bool ValidStatus(string? status)
    {
        return status is "ACTIVE" or "PAUSED" or "INACTIVE";
    }

    public DataResponsive<VenueListResponse> GetList(VenueListRequest request)
    {
        var response = new DataResponsive<VenueListResponse>();
        if (request.PageIndex < 1 || request.PageSize < 1 || (long)(request.PageIndex - 1) * request.PageSize > int.MaxValue
            || request.Keyword?.Length > 200 || request.FromDate > request.ToDate
            || (!string.IsNullOrEmpty(request.Status) && request.Status != "ALL" && !ValidStatus(request.Status)))
        {
            return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
        }
        try
        {
            var result = dao.GetList(new VenueQuery
            {
                Keyword = request.Keyword, Status = string.IsNullOrEmpty(request.Status) ? null : request.Status,
                FromDate = request.FromDate, ToDate = request.ToDate,
                PageIndex = request.PageIndex, PageSize = request.PageSize
            });
            if (result.ResponseCode != 1)
            {
                return response.returnData(result.ResponseCode, result.ResponseMessage);
            }
            return response.returnData(new VenueListResponse { Venues = result.Venues.Select(MapVenue).ToList(), TotalRecords = result.TotalRecords }, result.ResponseCode, result.ResponseMessage);
        }
        catch (Exception ex) { NLogLogger.PublishException(ex); return response.returnData(EResponseCode.EXCEPTION); }
    }

    public DataResponsive<VenueDetailResponse> GetById(VenueIdRequest request)
    {
        var response = new DataResponsive<VenueDetailResponse>();
        if (request.VenueID <= 0)
        {
            return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
        }
        try
        {
            var result = dao.GetById(request.VenueID);
            if (result.ResponseCode != 1)
            {
                return response.returnData(result.ResponseCode, result.ResponseMessage);
            }
            var venue = result.Venues.SingleOrDefault();
            if (venue == null || venue.VenueID != request.VenueID)
            {
                return response.returnData(EResponseCode.EXCEPTION, "Không tải được thông tin địa điểm.");
            }
            return response.returnData(new VenueDetailResponse
            {
                Venue = MapVenue(venue),
                Halls = result.Halls.Select(x => new VenueHall
                {
                    HallId = x.HallId,
                    HallName = x.HallName,
                    Capacity = x.Capacity,
                    Scale = x.Scale,
                    Status = x.Status,
                    BackgroundImageUrl = x.BackgroundImageUrl,
                    Note = x.Note,
                    TotalSeats = x.TotalSeats
                }).ToList()
            }, result.ResponseCode, result.ResponseMessage);
        }
        catch (Exception ex) { NLogLogger.PublishException(ex); return response.returnData(EResponseCode.EXCEPTION); }
    }

    public DataResponsive<List<VenueDropdownItem>> GetDropdown()
    {
        var response = new DataResponsive<List<VenueDropdownItem>>();
        try
        {
            var result = dao.GetDropdown();
            if (result.ResponseCode != 1)
            {
                return response.returnData(result.ResponseCode, result.ResponseMessage);
            }
            return response.returnData(result.Venues.Select(x => new VenueDropdownItem
            {
                VenueID = x.VenueID, VenueName = x.VenueName, VenueAddr = x.VenueAddr, Status = x.Status, TotalHalls = x.TotalHalls
            }).ToList(), result.ResponseCode, result.ResponseMessage);
        }
        catch (Exception ex) { NLogLogger.PublishException(ex); return response.returnData(EResponseCode.EXCEPTION); }
    }

    /// <inheritdoc/>
    public DataResponsive<VenueSaveResponse> Save(VenueSaveRequest request)
    {
        var response = new DataResponsive<VenueSaveResponse>();
        if (request.VenueID < 0 || string.IsNullOrWhiteSpace(request.VenueName) || request.VenueName.Length > 200
            || string.IsNullOrWhiteSpace(request.VenueAddr) || request.VenueAddr.Length > 300
            || !ValidStatus(request.Status) || request.UpdatedBy?.Length > 50)
        {
            return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Tên, địa chỉ hoặc trạng thái địa điểm không hợp lệ.");
        }
        if (Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") == true)
        {
            try
            {
                // The local procedure preserves fields absent from this form and commits status with metadata.
                var result = dao.Save(new VenueSaveData
                {
                    VenueID = request.VenueID,
                    VenueName = request.VenueName.Trim(),
                    VenueAddr = request.VenueAddr.Trim(),
                    Status = request.Status,
                    Note = null,
                    UpdatedBy = request.UpdatedBy
                });
                if (result.ResponseCode != 1)
                {
                    return response.returnData(result.ResponseCode, result.ResponseMessage);
                }
                return response.returnData(new VenueSaveResponse { NewVenueID = result.NewVenueID }, result.ResponseCode, result.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }
        var metadataSaved = false;
        try
        {
            string? note = null;
            var status = request.Status;
            var statusChanged = false;
            var metadataChanged = true;
            var name = request.VenueName.Trim();
            var address = request.VenueAddr.Trim();
            if (request.VenueID > 0)
            {
                var existing = GetById(new VenueIdRequest { VenueID = request.VenueID });
                if (existing.ResponseCode != 1)
                {
                    return response.returnData(existing.ResponseCode, existing.Description);
                }
                var venue = existing.Data.Venue!;
                statusChanged = request.Status != venue.Status;
                metadataChanged = name != venue.VenueName || address != venue.VenueAddr;
                status = venue.Status;
                note = venue.Note;
            }
            if (note?.Length > 500)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Ghi chú hiện tại vượt quá 500 ký tự; chưa lưu thay đổi.");
            }

            if (!metadataChanged && !statusChanged)
            {
                return response.returnData(new VenueSaveResponse { NewVenueID = request.VenueID }, 1, "Không có thay đổi thông tin địa điểm.");
            }

            VenueResult result;
            if (metadataChanged)
            {
                result = dao.Save(new VenueSaveData
                {
                    VenueID = request.VenueID, VenueName = name, VenueAddr = address,
                    Status = status, Note = note, UpdatedBy = request.UpdatedBy
                });
                if (result.ResponseCode != 1)
                {
                    return response.returnData(result.ResponseCode, result.ResponseMessage);
                }
                if (!statusChanged)
                {
                    return response.returnData(new VenueSaveResponse { NewVenueID = result.NewVenueID }, result.ResponseCode, result.ResponseMessage);
                }
                metadataSaved = true;
            }

            // Lưu thông tin và đổi trạng thái là hai bước riêng, không cùng giao dịch.
            result = dao.ChangeStatus(request.VenueID, request.Status, request.UpdatedBy);
            if (result.ResponseCode != 1)
            {
                if (metadataSaved)
                {
                    return response.returnData(result.ResponseCode,
                        "Thông tin địa điểm đã được cập nhật nhưng thay đổi trạng thái thất bại: " + result.ResponseMessage,
                        "VENUE_METADATA_SAVED");
                }
                return response.returnData(result.ResponseCode, result.ResponseMessage);
            }
            return response.returnData(new VenueSaveResponse { NewVenueID = request.VenueID }, result.ResponseCode, result.ResponseMessage);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            if (metadataSaved)
            {
                return response.returnData(EResponseCode.EXCEPTION,
                    "Thông tin địa điểm đã được cập nhật nhưng chưa xác nhận được kết quả thay đổi trạng thái. Vui lòng kiểm tra danh sách.",
                    "VENUE_METADATA_SAVED");
            }
            return response.returnData(EResponseCode.EXCEPTION);
        }
    }

    public DataResponsive Delete(VenueIdRequest request)
    {
        var response = new DataResponsive();
        if (request.VenueID <= 0 || request.UpdatedBy?.Length > 50)
        {
            return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
        }
        try
        {
            var existing = GetById(request);
            if (existing.ResponseCode != 1)
            {
                return response.returnData(existing.ResponseCode, existing.Description);
            }
            if (existing.Data.Venue!.TotalHalls != 0)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                    Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") == true
                        ? "Chỉ được xóa địa điểm chưa có rạp."
                        : "Chỉ được xóa địa điểm chưa hoạt động và chưa có rạp.");
            }
            if (Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") != true && existing.Data.Venue.Status != "INACTIVE")
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Chỉ được xóa địa điểm chưa hoạt động và chưa có rạp.");
            }
            // Kiểm tra trước không thay thế điều kiện xóa nguyên tử tại cơ sở dữ liệu.
            var result = dao.Delete(request.VenueID, request.UpdatedBy);
            return response.returnData(result.ResponseCode, result.ResponseMessage);
        }
        catch (Exception ex) { NLogLogger.PublishException(ex); return response.returnData(EResponseCode.EXCEPTION); }
    }

    private static VenueInfo MapVenue(VenueDto x)
    {
        return new()
        {
            VenueID = x.VenueID,
            VenueName = x.VenueName,
            VenueAddr = x.VenueAddr,
            Status = x.Status,
            StatusText = x.StatusText,
            Note = x.Note,
            TotalHalls = x.TotalHalls,
            TotalHallsLabel = x.TotalHallsLabel,
            HallNames = x.HallNames,
            CanDelete = x.CanDelete,
            CreatedDate = x.CreatedDate,
            CreatedBy = x.CreatedBy,
            UpdatedDate = x.UpdatedDate,
            UpdatedBy = x.UpdatedBy,
            LastModifiedAt = x.LastModifiedAt,
            LastModifiedBy = x.LastModifiedBy,
            TotalRecords = x.TotalRecords
        };
    }
}
