using APIClient.Ticket.CDN.IAPIClient;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.Admin;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Service.Admin.IService;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace Service.Admin.Service
{
    public class SystemManageService : ISystemManageService
    {
        private readonly ISystemManageDAO systemManageDAO;
        private readonly IMediaClient? mediaClient;

        public SystemManageService(ISystemManageDAO systemManageDAO, IMediaClient? mediaClient = null)
        {
            this.systemManageDAO = systemManageDAO;
            this.mediaClient = mediaClient;
        }

        private static bool HasValidLength(string? value, int maxLength)
        {
            return value == null || value.Length <= maxLength;
        }

        #region Sơ đồ rạp
        public DataResponsive HallManage_UpdateMetadataLocal(HallMetadataRequest requestData)
        {
            var response = new DataResponsive();
            if (Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") != true)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            if (requestData.HallId <= 0)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            if (string.IsNullOrWhiteSpace(requestData.HallName) || requestData.HallName.Length > 200)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            if (requestData.Note?.Length > 500)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            try
            {
                var result = systemManageDAO.Hall_UpdateMetadataLocal(requestData.HallId, requestData.HallName.Trim(), requestData.Note, requestData.UpdatedBy);
                return response.returnData(result.ResponseCode, result.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<HallManage_GetList_ResponseData>> HallManage_GetList(HallManage_GetList_RequestData requestData)
        {
            var responseData = new DataResponsive<HallManage_GetList_ResponseData>();
            var returnData = new HallManage_GetList_ResponseData();
            NLogLogger.LogInfo($"HallManage_GetList_RequestData: {JsonConvert.SerializeObject(requestData)}");
            if (requestData.FromDate > requestData.ToDate)
            {
                return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            try
            {
                var totalRecords = 0;
                var code = 0;
                var message = "";
                var daoRes = systemManageDAO.HallManage_GetList(requestData.Keyword, requestData.VenueId, requestData.Status,
                    requestData.FromDate, requestData.ToDate, requestData.PageIndex, requestData.PageSize,
                    requestData.RequestID, out totalRecords, out code, out message);
                if (code > 0)
                {
                    returnData.HallManages = daoRes;
                    returnData.TotalRecords = totalRecords;
                    responseData.returnData(returnData, code, message);
                }
                else
                {
                    responseData.returnData(code, message);
                }

                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive<HallManage_GetByID_ResponseData>> HallManage_GetById(HallManage_GetById_RequestData requestData)
        {
            var responseData = new DataResponsive<HallManage_GetByID_ResponseData>();
            var returnData = new HallManage_GetByID_ResponseData();
            try
            {
                var daoRes = systemManageDAO.HallManage_GetById(requestData.HallID, requestData.RequestID, out var code, out var message);

                if (code > 0 && daoRes != null && daoRes.HallId > 0)
                {
                    returnData.HallManageDetail = daoRes;
                    responseData.returnData(returnData, code, message);
                }
                else
                {
                    responseData.returnData(code > 0 ? EResponseCode.FAIL.Id : code, message);
                }

                NLogLogger.LogInfo($"HallManage_GetByID_ResponseData: {JsonConvert.SerializeObject(responseData)}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"HallManage_GetByID_ResponseData: {JsonConvert.SerializeObject(responseData)}");
                return responseData;
            }
        }

        /// <summary>
        /// Tạo rạp rồi lưu danh sách ghế; lỗi lưu ghế không hoàn tác bước tạo rạp.
        /// </summary>
        public async Task<DataResponsive<HallManage_Insert_ResponseData>> HallManage_Insert(HallManageInsert_RequestData requestData)
        {
            var responseData = new DataResponsive<HallManage_Insert_ResponseData>();
            var returnData = new HallManage_Insert_ResponseData();
            if (requestData.VenueId <= 0 || string.IsNullOrWhiteSpace(requestData.HallName) || string.IsNullOrWhiteSpace(requestData.Scale)
                || !HasValidLength(requestData.HallName, 200) || !HasValidLength(requestData.Scale, 100) || !HasValidLength(requestData.Note, 500))
            {
                return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, thongTinMoRong: "HALL_METADATA_INPUT_REJECTED");
            }
            NLogLogger.LogInfo($"HallManageInsert_RequestData: {JsonConvert.SerializeObject(requestData)}");
            var metadataSaveStarted = false;
            var metadataSaveOutcomeKnown = false;
            try
            {
                var backgroundUrl = requestData.BackgroundImageUrl?.Trim();
                if (string.IsNullOrEmpty(backgroundUrl) || backgroundUrl.Length > 500
                    || !(backgroundUrl.StartsWith("/", StringComparison.Ordinal) && !backgroundUrl.StartsWith("//", StringComparison.Ordinal)
                        || Uri.TryCreate(backgroundUrl, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
                {
                    backgroundUrl = null;
                }
                var daoReq = new HallSaveWizard_DbReq
                {
                    SaveKey = requestData.SaveKey, CoordinatesJson = requestData.CoordinatesJson,
                    BackgroundHash = requestData.BackgroundHash, SeatsJson = requestData.SeatsJson,
                    HallId = 0, VenueId = requestData.VenueId, HallName = requestData.HallName,
                    Capacity = requestData.Capacity, Scale = requestData.Scale, BackgroundImageUrl = backgroundUrl,
                    Note = requestData.Note, Status = "UNUSED", SeatTypesJson = requestData.SeatTypesJson,
                    UpdatedBy = requestData.CreatedBy
                };
                metadataSaveStarted = true;
                if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
                {
                    if (!Guid.TryParse(requestData.SaveKey, out _) || string.IsNullOrWhiteSpace(requestData.CoordinatesJson))
                    {
                        return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, thongTinMoRong: "HALL_METADATA_INPUT_REJECTED");
                    }
                    var atomic = systemManageDAO.Hall_Save_Atomic(daoReq, requestData.RequestID, out var atomicHallId);
                    metadataSaveOutcomeKnown = atomic.ResponseCode > 0 || atomic.ResponseCode is >= -9 and <= -1 or -99;
                    var replay = atomic.ResponseMessage == "HALL_ATOMIC_REPLAY";
                    var requestConflict = atomic.ResponseMessage == "HALL_ATOMIC_REQUEST_CONFLICT";
                    return responseData.returnData(new HallManage_Insert_ResponseData { NewHallID = atomicHallId }, atomic.ResponseCode,
                        replay ? "Đã lưu rạp." : requestConflict ? "Nội dung của lần lưu đã thay đổi. Vui lòng tải lại danh sách để kiểm tra." : atomic.ResponseMessage,
                        replay ? "HALL_ATOMIC_REPLAY" : requestConflict ? "HALL_ATOMIC_REQUEST_CONFLICT" : atomic.ResponseCode > 0 ? string.Empty
                            : metadataSaveOutcomeKnown ? "HALL_METADATA_NOT_PERSISTED" : "HALL_METADATA_AMBIGUOUS_UNSETTLED");
                }
                var daoRes = systemManageDAO.Hall_Save_Wizard(daoReq, requestData.RequestID, out var newHallID);
                metadataSaveOutcomeKnown = daoRes.ResponseCode > 0 || daoRes.ResponseCode is >= -9 and <= -1 or -99;
                if (daoRes.ResponseCode > 0)
                {
                    if (newHallID <= 0)
                    {
                        return responseData.returnData(EResponseCode.FAIL, "Không nhận được mã rạp mới hợp lệ. Đã dừng trước khi lưu ghế.");
                    }
                    returnData.NewHallID = newHallID;
                    var req = new HallImportSeatMap_RequestData
                    {
                        HallId = newHallID,
                        TempHallId = null,
                        SeatsJson = requestData.SeatsJson,
                        Mode = "SAVE",
                        UpdatedBy = requestData.CreatedBy
                    };
                    var result = await Hall_ImportSeatMap(req);
                    if (result.ResponseCode <= 0)
                    {
                        responseData.returnData(result.ResponseCode, result.Description);
                        return responseData;
                    }
                    responseData.returnData(returnData, result.ResponseCode, result.Description);
                }
                else
                {
                    // Chỉ mã từ chối hoặc rollback đã xác định mới cho phép thu hồi ảnh tải mới.
                    responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage,
                        daoRes.ResponseCode is >= -9 and <= -1 or -99 ? "HALL_METADATA_NOT_PERSISTED"
                            : daoRes.ResponseCode == EResponseCode.EXCEPTION_DATABASE_CONNECT.Id || daoRes.ResponseCode == EResponseCode.EXCEPTION.Id
                                ? "HALL_METADATA_AMBIGUOUS_UNSETTLED" : "HALL_METADATA_AMBIGUOUS");
                }

                NLogLogger.LogInfo($"HallManage_Insert_ResponseData: {JsonConvert.SerializeObject(responseData)}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION, thongTinMoRong: !metadataSaveStarted ? "HALL_METADATA_NOT_PERSISTED"
                    : metadataSaveOutcomeKnown ? "" : "HALL_METADATA_AMBIGUOUS_UNSETTLED");
                NLogLogger.LogInfo($"HallManage_Insert_ResponseData: {JsonConvert.SerializeObject(responseData)}");
                return responseData;
            }
        }

        public async Task<DataResponsive> Hall_ImportSeatMap(HallImportSeatMap_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"HallImportSeatMap_RequestData: {JsonConvert.SerializeObject(requestData)}");
            try
            {
                var daoReq = JsonConvert.DeserializeObject<HallImportSeatMap_DbReq>(JsonConvert.SerializeObject(requestData));

                var daoRes = systemManageDAO.Hall_ImportSeatMap(daoReq, requestData.RequestID);
                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);

                NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                return responseData;
            }
        }

        private async Task CleanupObsoleteHallBackground(int hallId, string? oldUrl, string? persistedUrl)
        {
            string? managedPath = null;
            try
            {
                var mediaRoot = Config.configuration["ImageUrlOptions:ImageRootUrl"];
                if (string.Equals(oldUrl, persistedUrl, StringComparison.Ordinal)
                    || !ContentSecurity.TryGetMediaPath(oldUrl, mediaRoot, out var oldPath)
                    || !oldPath.StartsWith("CMS-Editor/", StringComparison.Ordinal)
                    || ContentSecurity.TryGetMediaPath(persistedUrl, mediaRoot, out var newPath) && oldPath == newPath)
                {
                    return;
                }
                if (mediaClient == null)
                {
                    return;
                }
                // Chỉ xóa nền cũ khi đọc lại xác nhận ảnh thay thế đã được lưu.
                var persisted = systemManageDAO.HallManage_GetById(hallId, "", out var readCode, out _);
                if (readCode <= 0 || persisted == null || persisted.HallId != hallId
                    || !ContentSecurity.TryGetMediaPath(persisted.BackgroundImageUrl, mediaRoot, out var persistedPath)
                    || !ContentSecurity.TryGetMediaPath(persistedUrl, mediaRoot, out var expectedPath)
                    || persistedPath != expectedPath)
                {
                    return;
                }
                managedPath = oldPath;
                var result = await mediaClient!.DeleteObject(new MediaRequest.DeleteObjectByFullPathRequestData { FullPath = oldUrl });
                if (result == null || result.ResponseCode <= 0)
                {
                    NLogLogger.LogInfo(JsonConvert.SerializeObject(new
                    {
                        Event = "C02_BACKGROUND_MEDIA", HallId = hallId, Stage = "POST_METADATA_SAVE",
                        Reason = "OLD_MEDIA_DELETE_FAILED", Ownership = "OLD_OBSOLETE", ManagedPath = managedPath,
                        Reconciliation = "NOT_APPLICABLE", Attempt = 1, Retry = "RETRY_NOT_SAFE", ResponseCode = result?.ResponseCode
                    }));
                }
            }
            catch (Exception ex)
            {
                try
                {
                    NLogLogger.LogInfo(JsonConvert.SerializeObject(new
                    {
                        Event = "C02_BACKGROUND_MEDIA", HallId = hallId, Stage = "POST_METADATA_SAVE",
                        Reason = "OLD_MEDIA_DELETE_FAILED", Ownership = "OLD_OBSOLETE", ManagedPath = managedPath,
                        Reconciliation = "NOT_APPLICABLE", Attempt = 1, Retry = "RETRY_NOT_SAFE", ErrorType = ex.GetType().Name
                    }));
                }
                catch
                {
                    // Lỗi ghi log không được đổi kết quả lưu thông tin rạp.
                }
            }
        }

        /// <summary>
        /// Đọc khóa ghế theo hàng và số ghế để đối chiếu dữ liệu trước khi sửa.
        /// </summary>
        private static HashSet<string>? ReadHallSeatKeys(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var seat in JArray.Parse(json))
            {
                if (seat is not JObject || seat["RowName"]?.Type != JTokenType.String || seat["SeatNumber"]?.Type != JTokenType.Integer)
                {
                    return null;
                }
                var row = seat["RowName"]!.Value<string>()!.Trim().ToUpperInvariant();
                var number = seat["SeatNumber"]!.Value<long>();
                if (row.Length == 0 || number <= 0 || number > int.MaxValue || !keys.Add(row + ":" + number))
                {
                    return null;
                }
            }
            return keys;
        }

        /// <summary>
        /// Kiểm tra danh sách ghế khớp dữ liệu gốc và chỉ thiếu ghế khi có yêu cầu xóa hoặc thay thế rõ ràng.
        /// </summary>
        private static bool HasCompleteHallSeatEdit(HallManageUpdate_RequestData request, HallManageDetail original)
        {
            if (string.IsNullOrWhiteSpace(request.SeatMapEditIntentJson))
            {
                return false;
            }
            try
            {
                var persisted = ReadHallSeatKeys(original.SeatMapJson);
                var submitted = ReadHallSeatKeys(request.SeatsJson);
                var intent = JObject.Parse(request.SeatMapEditIntentJson);
                if (persisted == null || submitted == null || submitted.Count == 0 || submitted.Count != request.Capacity
                    || intent["OriginalSeatKeys"] is not JArray originalKeys || intent["RemovedSeatKeys"] is not JArray removedKeys)
                {
                    return false;
                }
                var replacementToken = intent["ReplacementSeatKeys"];
                if (replacementToken != null && replacementToken.Type != JTokenType.Null && replacementToken is not JArray)
                {
                    return false;
                }
                var replacementKeys = replacementToken as JArray;
                if (replacementKeys?.Count == 0)
                {
                    return false;
                }
                foreach (var array in new[] { originalKeys, removedKeys, replacementKeys })
                {
                    if (array != null && (array.Any(key => key.Type != JTokenType.String || string.IsNullOrWhiteSpace(key.Value<string>()))
                        || array.Select(key => key.Value<string>()!).Distinct(StringComparer.OrdinalIgnoreCase).Count() != array.Count))
                    {
                        return false;
                    }
                }
                if (!persisted.SetEquals(originalKeys.Values<string>()))
                {
                    return false;
                }
                var baseline = replacementKeys == null ? persisted : new HashSet<string>(replacementKeys.Values<string>()!, StringComparer.OrdinalIgnoreCase);
                var removed = new HashSet<string>(removedKeys.Values<string>()!, StringComparer.OrdinalIgnoreCase);
                return removed.IsSubsetOf(baseline) && !removed.Overlaps(submitted)
                    && baseline.All(key => submitted.Contains(key) || removed.Contains(key));
            }
            catch (Exception exception) when (exception is JsonException or FormatException or OverflowException)
            {
                return false;
            }
        }

        /// <summary>
        /// Kiểm tra ý định sửa ghế rồi lưu thông tin rạp và ghế qua hai bước riêng, không hoàn tác bước đã lưu.
        /// </summary>
        public async Task<DataResponsive> HallManage_Update(HallManageUpdate_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"HallManageUpdate_RequestData: {JsonConvert.SerializeObject(requestData)}");
            var metadataSaveStarted = false;
            var metadataSaveOutcomeKnown = false;
            try
            {
                if (requestData.HallId <= 0 || requestData.VenueId <= 0
                    || string.IsNullOrWhiteSpace(requestData.HallName) || string.IsNullOrWhiteSpace(requestData.Scale)
                    || !HasValidLength(requestData.HallName, 200) || !HasValidLength(requestData.Scale, 100) || !HasValidLength(requestData.Note, 500))
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, thongTinMoRong: "HALL_METADATA_INPUT_REJECTED");
                }
                var detail = systemManageDAO.HallManage_GetById(requestData.HallId, requestData.RequestID, out var readCode, out var readMessage);
                if (readCode <= 0 || detail == null || detail.HallId != requestData.HallId)
                {
                    return responseData.returnData(readCode > 0 ? EResponseCode.FAIL.Id : readCode, readMessage, "HALL_METADATA_NOT_PERSISTED");
                }
                if (detail.StoredStatus != "UNUSED" && detail.StoredStatus != "IN_USE" && detail.StoredStatus != "CLOSED")
                {
                    return responseData.returnData(EResponseCode.FAIL, "Trạng thái lưu của rạp không hợp lệ. Đã dừng lưu.", "HALL_METADATA_NOT_PERSISTED");
                }
                  var hasSavedRequest = false;
                  if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled") && Guid.TryParse(requestData.SaveKey, out _))
                  {
                      var saved = systemManageDAO.Hall_GetSavedRequest(requestData.UpdatedBy, requestData.SaveKey, requestData.RequestID);
                      if (saved.ResponseCode < 0)
                      {
                          return responseData.returnData(saved.ResponseCode, saved.ResponseMessage, "HALL_METADATA_AMBIGUOUS_UNSETTLED");
                      }
                      hasSavedRequest = saved.ResponseCode == 1;
                  }
                  if (!hasSavedRequest && !HasCompleteHallSeatEdit(requestData, detail))
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                        "Danh sách ghế chưa đầy đủ hoặc đã thay đổi. Chỉ xóa/thay thế ghế bằng thao tác Xóa hoặc Import; vui lòng mở lại rạp nếu dữ liệu bị thiếu.",
                        "HALL_METADATA_NOT_PERSISTED");
                }
                var oldBackgroundUrl = detail.BackgroundImageUrl;
                var backgroundUrl = requestData.BackgroundImageUrl?.Trim();
                if (string.IsNullOrEmpty(backgroundUrl) || backgroundUrl.Length > 500
                    || !(backgroundUrl.StartsWith("/", StringComparison.Ordinal) && !backgroundUrl.StartsWith("//", StringComparison.Ordinal)
                        || Uri.TryCreate(backgroundUrl, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
                {
                    backgroundUrl = detail.BackgroundImageUrl;
                }
                var daoReq = new HallSaveWizard_DbReq
                {
                    SaveKey = requestData.SaveKey, CoordinatesJson = requestData.CoordinatesJson,
                    BackgroundHash = requestData.BackgroundHash, SeatsJson = requestData.SeatsJson,
                    HallId = requestData.HallId, VenueId = requestData.VenueId, HallName = requestData.HallName,
                    Capacity = requestData.Capacity, Scale = requestData.Scale, BackgroundImageUrl = backgroundUrl,
                    Note = requestData.Note, Status = detail.StoredStatus, SeatTypesJson = requestData.SeatTypesJson,
                    UpdatedBy = requestData.UpdatedBy
                };
                metadataSaveStarted = true;
                if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
                {
                    if (!Guid.TryParse(requestData.SaveKey, out _) || string.IsNullOrWhiteSpace(requestData.CoordinatesJson))
                    {
                        return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, thongTinMoRong: "HALL_METADATA_INPUT_REJECTED");
                    }
                    var atomic = systemManageDAO.Hall_Save_Atomic(daoReq, requestData.RequestID, out _);
                    metadataSaveOutcomeKnown = atomic.ResponseCode > 0 || atomic.ResponseCode is >= -9 and <= -1 or -99;
                    var replay = atomic.ResponseMessage == "HALL_ATOMIC_REPLAY";
                    var requestConflict = atomic.ResponseMessage == "HALL_ATOMIC_REQUEST_CONFLICT";
                    if (atomic.ResponseCode > 0 && !replay)
                    {
                        await CleanupObsoleteHallBackground(requestData.HallId, oldBackgroundUrl, backgroundUrl);
                    }
                    return responseData.returnData(atomic.ResponseCode, replay ? "Đã lưu rạp." : requestConflict ? "Nội dung của lần lưu đã thay đổi. Vui lòng tải lại danh sách để kiểm tra." : atomic.ResponseMessage,
                        replay ? "HALL_ATOMIC_REPLAY" : requestConflict ? "HALL_ATOMIC_REQUEST_CONFLICT" : atomic.ResponseCode > 0 ? string.Empty
                            : metadataSaveOutcomeKnown ? "HALL_METADATA_NOT_PERSISTED" : "HALL_METADATA_AMBIGUOUS_UNSETTLED");
                }
                var daoRes = systemManageDAO.Hall_Save_Wizard(daoReq, requestData.RequestID, out _);
                metadataSaveOutcomeKnown = daoRes.ResponseCode > 0 || daoRes.ResponseCode is >= -9 and <= -1 or -99;
                if (daoRes.ResponseCode > 0)
                {
                    // Lỗi lưu ghế hoặc tọa độ sau đó không hoàn tác thông tin rạp đã lưu.
                    await CleanupObsoleteHallBackground(requestData.HallId, oldBackgroundUrl, backgroundUrl);
                    var req = new HallImportSeatMap_RequestData
                    {
                        HallId = requestData.HallId,
                        TempHallId = requestData.TempHallId,
                        SeatsJson = requestData.SeatsJson,
                        Mode = "SAVE",
                        UpdatedBy = requestData.UpdatedBy
                    };
                    var result = await Hall_ImportSeatMap(req);
                    if (result.ResponseCode <= 0)
                    {
                        responseData.returnData(result.ResponseCode, result.Description);
                        return responseData;
                    }
                    responseData.returnData(result.ResponseCode, result.Description);
                }
                else
                {
                    responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage,
                        daoRes.ResponseCode is >= -9 and <= -1 or -99 ? "HALL_METADATA_NOT_PERSISTED"
                            : daoRes.ResponseCode == EResponseCode.EXCEPTION_DATABASE_CONNECT.Id || daoRes.ResponseCode == EResponseCode.EXCEPTION.Id
                                ? "HALL_METADATA_AMBIGUOUS_UNSETTLED" : "HALL_METADATA_AMBIGUOUS");
                }

                NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION, thongTinMoRong: !metadataSaveStarted ? "HALL_METADATA_NOT_PERSISTED"
                    : metadataSaveOutcomeKnown ? "" : "HALL_METADATA_AMBIGUOUS_UNSETTLED");
                NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                return responseData;
            }
        }

        public async Task<DataResponsive> Hall_UpdateSeatCoordinates(HallUpdateSeatCoordinates_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"HallUpdateSeatCoordinates_RequestData: {JsonConvert.SerializeObject(requestData)}");
            try
            {
                var daoReq = JsonConvert.DeserializeObject<HallUpdateSeatCoordinates_DbReq>(JsonConvert.SerializeObject(requestData));

                var daoRes = systemManageDAO.Hall_UpdateSeatCoordinates(daoReq, requestData.RequestID);
                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);

                NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                return responseData;
            }
        }

        public async Task<DataResponsive> HallManage_ChangeStatus(HallManageChangeStatus_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"HallManageChangeStatus_RequestData: {JsonConvert.SerializeObject(requestData)}");
            try
            {
                if (requestData.HallId <= 0
                    || string.IsNullOrEmpty(requestData.Action) || string.IsNullOrEmpty(requestData.UpdatedBy)
                    || (!requestData.Action.Equals("OPEN") && !requestData.Action.Equals("CLOSE")))
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, thongTinMoRong: null);
                }

                var daoReq = JsonConvert.DeserializeObject<HallManageChangeStatus_DbReq>(JsonConvert.SerializeObject(requestData));

                var daoRes = systemManageDAO.HallManage_ChangeStatus(daoReq, requestData.RequestID);
                if (daoRes.ResponseCode > 0)
                {
                    responseData.returnData(EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.ResponseCode = daoRes.ResponseCode;
                    responseData.Description = daoRes.ResponseMessage;
                }

                NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                return responseData;
            }
        }

        public async Task<DataResponsive> HallManage_Delete(HallManageDelete_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"HallManageDelete_RequestData: {JsonConvert.SerializeObject(requestData)}");
            try
            {
                if (requestData.HallId <= 0
                    || string.IsNullOrEmpty(requestData.DeletedBy))
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, thongTinMoRong: null);
                }

                var daoReq = JsonConvert.DeserializeObject<HallManageDelete_DbReq>(JsonConvert.SerializeObject(requestData));

                var daoRes = systemManageDAO.HallManage_Delete(daoReq, requestData.RequestID);
                if (daoRes.ResponseCode > 0)
                {
                    responseData.returnData(EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.ResponseCode = daoRes.ResponseCode;
                    responseData.Description = daoRes.ResponseMessage;
                }

                NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                return responseData;
            }
        }

        public async Task<DataResponsive<HallGetSeatMap_ResponseData>> Hall_GetSeatMap(HallGetSeatMap_RequestData requestData)
        {
            var responseData = new DataResponsive<HallGetSeatMap_ResponseData>();
            var returnData = new HallGetSeatMap_ResponseData();
            NLogLogger.LogInfo($"HallGetSeatMap_RequestData: {JsonConvert.SerializeObject(requestData)}");
            try
            {
                var code = 0;
                var message = "";
                var daoRes = systemManageDAO.Hall_GetSeatMap(requestData.HallId, DateTime.Now.Ticks.ToString(), out code, out message);
                if (code > 0)
                {
                    returnData.SeatMapViews = daoRes;
                    responseData.returnData(returnData, code, message);
                }
                else
                {
                    responseData.returnData(code, message);
                }

                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive<HallSeatTypeGetByHall_ResponseData>> HallSeatType_GetByHall(HallSeatTypeGetByHall_RequestData requestData)
        {
            var responseData = new DataResponsive<HallSeatTypeGetByHall_ResponseData>();
            var returnData = new HallSeatTypeGetByHall_ResponseData();
            NLogLogger.LogInfo($"HallSeatTypeGetByHall_RequestData: {JsonConvert.SerializeObject(requestData)}");
            try
            {
                var code = 0;
                var message = "";
                var daoRes = systemManageDAO.HallSeatType_GetByHall(requestData.HallId, DateTime.Now.Ticks.ToString(), out code, out message);
                if (code > 0)
                {
                    returnData.HallSeatTypes = daoRes;
                    responseData.returnData(returnData, EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL);
                }

                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }
        #endregion

        #region Quản lý tin tức
        public async Task<DataResponsive<NewsManage_ResponseData>> News_GetTree(News_GetTree_RequestData requestData)
        {
            var responseData = new DataResponsive<NewsManage_ResponseData>();
            var returnData = new NewsManage_ResponseData();
            NLogLogger.LogInfo($"News_GetTree_RequestData: {JsonConvert.SerializeObject(requestData)}");
            try
            {
                var totalRecords = 0;
                var daoRes = systemManageDAO.News_GetTree(requestData.Keyword, requestData.Status, requestData.PageIndex, requestData.PageSize, requestData.RequestID, out totalRecords);
                if (totalRecords < 0)
                {
                    return responseData.returnData(EResponseCode.FAIL);
                }

                returnData.NewsManages = daoRes;
                returnData.TotalRecords = totalRecords;
                responseData.returnData(returnData, EResponseCode.SUCCESS);

                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public Task<DataResponsive<NewsCategory_ResponseData>> NewsCategory_GetList(NewsCategory_GetList_RequestData requestData)
        {
            try
            {
                var responseData = new DataResponsive<NewsCategory_ResponseData>();
                try
                {
                    var keyword = string.IsNullOrWhiteSpace(requestData.Keyword) ? null : requestData.Keyword.Trim();
                    var status = string.IsNullOrWhiteSpace(requestData.Status) ? null : requestData.Status.Trim().ToUpperInvariant();
                    if (keyword != null && keyword.Length > 100)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (status != null && status != "ACTIVE" && status != "HIDDEN" && status != "ALL")
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (requestData.PageIndex <= 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (requestData.PageSize <= 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    var totalRecords = 0;
                    var daoRes = systemManageDAO.NewsCategory_GetList(keyword, status, requestData.PageIndex, requestData.PageSize,
                        requestData.RequestID, out totalRecords, out var responseCode, out var responseMessage);

                    if (responseCode != EResponseCode.SUCCESS.Id)
                    {
                        return Task.FromResult(responseData.returnData(responseCode, responseMessage));
                    }

                    return Task.FromResult(responseData.returnData(new NewsCategory_ResponseData
                    {
                        NewsCategories = daoRes,
                        TotalRecords = totalRecords
                    }, responseCode, responseMessage));
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                    return Task.FromResult(responseData.returnData(EResponseCode.EXCEPTION_DATABASE, "Lỗi hệ thống khi xử lý danh mục bài viết."));
                }
            }
            catch (OperationCanceledException ex)
            {
                // Preserve cancellation and faulted tasks when removing the async state machine.
                var completionSource = new TaskCompletionSource<DataResponsive<NewsCategory_ResponseData>>();
                completionSource.SetCanceled(ex.CancellationToken);
                return completionSource.Task;
            }
            catch (Exception ex)
            {
                return Task.FromException<DataResponsive<NewsCategory_ResponseData>>(ex);
            }
        }

        public Task<DataResponsive<NewsCategory_Detail_ResponseData>> NewsCategory_GetById(NewsCategoryGetById_RequestData requestData)
        {
            try
            {
                var responseData = new DataResponsive<NewsCategory_Detail_ResponseData>();
                try
                {
                    if (requestData.CategoryID <= 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    var category = systemManageDAO.NewsCategory_GetById(requestData.CategoryID, requestData.RequestID, out var totalRecords, out var responseCode, out var responseMessage);

                    if (responseCode != EResponseCode.SUCCESS.Id)
                    {
                        return Task.FromResult(responseData.returnData(responseCode, responseMessage));
                    }

                    if (totalRecords == 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, "Không tìm thấy danh mục bài viết."));
                    }

                    if (category == null)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, "Không tìm thấy danh mục bài viết."));
                    }

                    return Task.FromResult(responseData.returnData(new NewsCategory_Detail_ResponseData
                    {
                        TotalRecords = totalRecords,
                        NewsCategory = category
                    }, responseCode, responseMessage));
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                    return Task.FromResult(responseData.returnData(EResponseCode.EXCEPTION_DATABASE, "Lỗi hệ thống khi xử lý danh mục bài viết."));
                }
            }
            catch (OperationCanceledException ex)
            {
                var completionSource = new TaskCompletionSource<DataResponsive<NewsCategory_Detail_ResponseData>>();
                completionSource.SetCanceled(ex.CancellationToken);
                return completionSource.Task;
            }
            catch (Exception ex)
            {
                return Task.FromException<DataResponsive<NewsCategory_Detail_ResponseData>>(ex);
            }
        }

        public Task<DataResponsive<NewsArticle_GetList_ResponseData>> NewsArticle_GetList(NewsArticle_GetList_RequestData requestData)
        {
            try
            {
                var responseData = new DataResponsive<NewsArticle_GetList_ResponseData>();
                NLogLogger.LogInfo($"NewsArticle_GetList_RequestData: {JsonConvert.SerializeObject(requestData)}");
                try
                {
                    var totalRecords = 0;
                    var code = 0;
                    var message = "";
                    var daoRes = systemManageDAO.NewsArticle_GetList(requestData.Keyword, requestData.CategoryID, requestData.Status,
                        requestData.FromDate, requestData.ToDate,
                        requestData.PageIndex, requestData.PageSize,
                        requestData.RequestID, out totalRecords, out code, out message);

                    if (code != EResponseCode.SUCCESS.Id)
                    {
                        return Task.FromResult(responseData.returnData(code, message));
                    }

                    return Task.FromResult(responseData.returnData(new NewsArticle_GetList_ResponseData
                    {
                        NewsArticles = daoRes,
                        TotalRecords = totalRecords
                    }, code, message));
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                    return Task.FromResult(responseData.returnData(EResponseCode.EXCEPTION));
                }
            }
            catch (OperationCanceledException ex)
            {
                var completionSource = new TaskCompletionSource<DataResponsive<NewsArticle_GetList_ResponseData>>();
                completionSource.SetCanceled(ex.CancellationToken);
                return completionSource.Task;
            }
            catch (Exception ex)
            {
                return Task.FromException<DataResponsive<NewsArticle_GetList_ResponseData>>(ex);
            }
        }

        public Task<DataResponsive<NewsCategory_Insert_ResponseData>> NewsCategory_Insert(NewsCategoryInsert_RequestData requestData)
        {
            try
            {
                var responseData = new DataResponsive<NewsCategory_Insert_ResponseData>();
                NLogLogger.LogInfo($"NewsCategoryInsert_RequestData: {JsonConvert.SerializeObject(requestData)}");
                try
                {
                    var categoryName = string.IsNullOrWhiteSpace(requestData.CategoryName) ? null : requestData.CategoryName.Trim();
                    var slug = string.IsNullOrWhiteSpace(requestData.Slug) ? null : requestData.Slug.Trim();
                    var subTags = string.IsNullOrWhiteSpace(requestData.SubTags) ? null : requestData.SubTags.Trim();
                    var status = string.IsNullOrWhiteSpace(requestData.Status) ? null : requestData.Status.Trim().ToUpperInvariant();
                    var createdBy = string.IsNullOrWhiteSpace(requestData.CreatedBy) ? null : requestData.CreatedBy.Trim();

                    if (categoryName == null)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (categoryName.Length > 200)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (slug != null && slug.Length > 200)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (subTags != null && subTags.Length > 500)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (status != null && status != "ACTIVE" && status != "HIDDEN")
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (createdBy != null && createdBy.Length > 50)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    var daoRequest = new NewsCategoryInsert_DbReq
                    {
                        CategoryName = categoryName,
                        Slug = slug,
                        SubTags = subTags,
                        Status = status,
                        CreatedBy = createdBy
                    };
                    var daoRes = systemManageDAO.NewsCategory_Insert(daoRequest, requestData.RequestID, out var newCategoryID);

                    if (daoRes.ResponseCode != EResponseCode.SUCCESS.Id)
                    {
                        responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                        NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                        return Task.FromResult(responseData);
                    }

                    responseData.returnData(new NewsCategory_Insert_ResponseData
                    {
                        NewCategoryID = newCategoryID
                    }, daoRes.ResponseCode, daoRes.ResponseMessage);
                    NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                    return Task.FromResult(responseData);
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                    responseData.returnData(EResponseCode.EXCEPTION_DATABASE, "Lỗi hệ thống khi xử lý danh mục bài viết.");
                    NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                    return Task.FromResult(responseData);
                }
            }
            catch (OperationCanceledException ex)
            {
                var completionSource = new TaskCompletionSource<DataResponsive<NewsCategory_Insert_ResponseData>>();
                completionSource.SetCanceled(ex.CancellationToken);
                return completionSource.Task;
            }
            catch (Exception ex)
            {
                return Task.FromException<DataResponsive<NewsCategory_Insert_ResponseData>>(ex);
            }
        }

        public Task<DataResponsive> NewsCategory_Update(NewsCategoryUpdate_RequestData requestData)
        {
            try
            {
                var responseData = new DataResponsive();
                NLogLogger.LogInfo($"NewsCategoryUpdate_RequestData: {JsonConvert.SerializeObject(requestData)}");
                try
                {
                    var categoryName = string.IsNullOrWhiteSpace(requestData.CategoryName) ? null : requestData.CategoryName.Trim();
                    var slug = string.IsNullOrWhiteSpace(requestData.Slug) ? null : requestData.Slug.Trim();
                    var subTags = string.IsNullOrWhiteSpace(requestData.SubTags) ? null : requestData.SubTags.Trim();
                    var status = string.IsNullOrWhiteSpace(requestData.Status) ? null : requestData.Status.Trim().ToUpperInvariant();
                    var updatedBy = string.IsNullOrWhiteSpace(requestData.UpdatedBy) ? null : requestData.UpdatedBy.Trim();

                    if (requestData.CategoryID <= 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (categoryName == null)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (categoryName.Length > 200)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (slug != null && slug.Length > 200)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (subTags != null && subTags.Length > 500)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (status != null && status != "ACTIVE" && status != "HIDDEN")
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (updatedBy != null && updatedBy.Length > 50)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    var current = systemManageDAO.NewsCategory_GetById(requestData.CategoryID, requestData.RequestID, out var totalRecords, out var detailCode, out var detailMessage);
                    if (detailCode != EResponseCode.SUCCESS.Id)
                    {
                        return Task.FromResult(responseData.returnData(detailCode, detailMessage));
                    }

                    if (totalRecords == 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, "Không tìm thấy danh mục bài viết."));
                    }

                    if (current == null)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, "Không tìm thấy danh mục bài viết."));
                    }

                    if (current.IsProtect)
                    {
                        return Task.FromResult(responseData.returnData(-2, "Danh mục được bảo vệ, không thể cập nhật."));
                    }

                    var daoRes = systemManageDAO.NewsCategory_Update(new NewsCategoryUpdate_DbReq
                    {
                        CategoryID = requestData.CategoryID,
                        CategoryName = categoryName,
                        Slug = slug,
                        SubTags = subTags,
                        Status = status,
                        UpdatedBy = updatedBy
                    }, requestData.RequestID);
                    responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);

                    NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                    return Task.FromResult(responseData);
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                    responseData.returnData(EResponseCode.EXCEPTION_DATABASE, "Lỗi hệ thống khi xử lý danh mục bài viết.");
                    NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                    return Task.FromResult(responseData);
                }
            }
            catch (OperationCanceledException ex)
            {
                var completionSource = new TaskCompletionSource<DataResponsive>();
                completionSource.SetCanceled(ex.CancellationToken);
                return completionSource.Task;
            }
            catch (Exception ex)
            {
                return Task.FromException<DataResponsive>(ex);
            }
        }

        public Task<DataResponsive> NewsCategory_ToggleStatus(NewsCategoryToggleStatus_RequestData requestData)
        {
            try
            {
                var responseData = new DataResponsive();
                NLogLogger.LogInfo($"NewsCategoryToggleStatus_RequestData: {JsonConvert.SerializeObject(requestData)}");
                try
                {
                    var updatedBy = string.IsNullOrWhiteSpace(requestData.UpdatedBy) ? null : requestData.UpdatedBy.Trim();
                    if (requestData.CategoryID <= 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (updatedBy != null && updatedBy.Length > 50)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    var current = systemManageDAO.NewsCategory_GetById(requestData.CategoryID, requestData.RequestID, out var totalRecords, out var detailCode, out var detailMessage);
                    if (detailCode != EResponseCode.SUCCESS.Id)
                    {
                        return Task.FromResult(responseData.returnData(detailCode, detailMessage));
                    }

                    if (totalRecords == 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, "Không tìm thấy danh mục bài viết."));
                    }

                    if (current == null)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, "Không tìm thấy danh mục bài viết."));
                    }

                    if (current.IsProtect)
                    {
                        return Task.FromResult(responseData.returnData(-2, "Danh mục được bảo vệ, không thể thay đổi trạng thái."));
                    }

                    var daoRes = systemManageDAO.NewsCategory_ToggleStatus(new NewsCategoryToggleStatus_DbReq
                    {
                        CategoryID = requestData.CategoryID,
                        UpdatedBy = updatedBy
                    }, requestData.RequestID);
                    responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);

                    NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                    return Task.FromResult(responseData);
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                    responseData.returnData(EResponseCode.EXCEPTION_DATABASE, "Lỗi hệ thống khi xử lý danh mục bài viết.");
                    NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                    return Task.FromResult(responseData);
                }
            }
            catch (OperationCanceledException ex)
            {
                var completionSource = new TaskCompletionSource<DataResponsive>();
                completionSource.SetCanceled(ex.CancellationToken);
                return completionSource.Task;
            }
            catch (Exception ex)
            {
                return Task.FromException<DataResponsive>(ex);
            }
        }

        public Task<DataResponsive> NewsCategory_Delete(NewsCategoryDelete_RequestData requestData)
        {
            try
            {
                var responseData = new DataResponsive();
                NLogLogger.LogInfo($"NewsCategoryDelete_RequestData: {JsonConvert.SerializeObject(requestData)}");
                try
                {
                    var deletedBy = string.IsNullOrWhiteSpace(requestData.DeletedBy) ? null : requestData.DeletedBy.Trim();
                    if (requestData.CategoryID <= 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (deletedBy != null && deletedBy.Length > 50)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    var current = systemManageDAO.NewsCategory_GetById(requestData.CategoryID, requestData.RequestID, out var totalRecords, out var detailCode, out var detailMessage);
                    if (detailCode != EResponseCode.SUCCESS.Id)
                    {
                        return Task.FromResult(responseData.returnData(detailCode, detailMessage));
                    }

                    if (totalRecords == 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, "Không tìm thấy danh mục bài viết."));
                    }

                    if (current == null)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, "Không tìm thấy danh mục bài viết."));
                    }

                    if (current.IsProtect)
                    {
                        return Task.FromResult(responseData.returnData(-2, "Danh mục được bảo vệ, không thể xóa."));
                    }

                    var daoRes = systemManageDAO.NewsCategory_Delete(new NewsCategoryDelete_DbReq
                    {
                        CategoryID = requestData.CategoryID,
                        DeletedBy = deletedBy
                    }, requestData.RequestID);
                    responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);

                    NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                    return Task.FromResult(responseData);
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                    responseData.returnData(EResponseCode.EXCEPTION_DATABASE, "Lỗi hệ thống khi xử lý danh mục bài viết.");
                    NLogLogger.LogInfo($"responseData: {JsonConvert.SerializeObject(responseData)}");
                    return Task.FromResult(responseData);
                }
            }
            catch (OperationCanceledException ex)
            {
                var completionSource = new TaskCompletionSource<DataResponsive>();
                completionSource.SetCanceled(ex.CancellationToken);
                return completionSource.Task;
            }
            catch (Exception ex)
            {
                return Task.FromException<DataResponsive>(ex);
            }
        }

        public Task<DataResponsive<NewsArticle_ResponseData>> NewsArticle_GetById(NewsArticleGetById_RequestData requestData)
        {
            try
            {
                var responseData = new DataResponsive<NewsArticle_ResponseData>();
                try
                {
                    if (requestData.ArticleID <= 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    var article = systemManageDAO.NewsArticle_GetById(requestData.ArticleID, requestData.RequestID, out var responseCode, out var responseMessage);
                    if (responseCode != EResponseCode.SUCCESS.Id)
                    {
                        return Task.FromResult(responseData.returnData(responseCode, responseMessage));
                    }

                    if (article == null)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, "Không tìm thấy bài viết."));
                    }

                    article.ContentHTML = ContentSecurity.SanitizeHtml(article.ContentHTML);
                    return Task.FromResult(responseData.returnData(new NewsArticle_ResponseData { NewsArticle = article }, responseCode, responseMessage));
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                    return Task.FromResult(responseData.returnData(EResponseCode.EXCEPTION_DATABASE, EResponseCode.EXCEPTION.Name));
                }
            }
            catch (OperationCanceledException ex)
            {
                var completionSource = new TaskCompletionSource<DataResponsive<NewsArticle_ResponseData>>();
                completionSource.SetCanceled(ex.CancellationToken);
                return completionSource.Task;
            }
            catch (Exception ex)
            {
                return Task.FromException<DataResponsive<NewsArticle_ResponseData>>(ex);
            }
        }

        public Task<DataResponsive<NewsArticle_Insert_ResponseData>> NewsArticle_Insert(NewsArticleInsert_RequestData requestData)
        {
            try
            {
                var responseData = new DataResponsive<NewsArticle_Insert_ResponseData>();
                try
                {
                    var createdBy = string.IsNullOrWhiteSpace(requestData.CreatedBy) ? null : requestData.CreatedBy.Trim();
                    if (string.IsNullOrWhiteSpace(requestData.Title))
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (requestData.Title != null && requestData.Title.Length > 300)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (requestData.SubTag != null && requestData.SubTag.Length > 100)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (requestData.CategoryID.HasValue && requestData.CategoryID.Value <= 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (requestData.Status != null && requestData.Status != "ACTIVE" && requestData.Status != "HIDDEN")
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (createdBy != null && createdBy.Length > 50)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    var daoRequest = new NewsArticleInsert_DbReq
                    {
                        Title = requestData.Title,
                        SubTag = requestData.SubTag,
                        Description = requestData.Description,
                        CategoryID = requestData.CategoryID,
                        ThumbnailUrl = requestData.ThumbnailUrl,
                        ContentHTML = requestData.ContentHTML == null ? null : ContentSecurity.SanitizeHtml(requestData.ContentHTML),
                        PublishedAt = requestData.PublishedAt,
                        Status = requestData.Status,
                        CreatedBy = createdBy,
                        Slug = requestData.Slug,
                        SeoTitle = requestData.SeoTitle,
                        SeoDescription = requestData.SeoDescription,
                        SeoKeyword = requestData.SeoKeyword,
                        SeoImage = requestData.SeoImage
                    };
                    var daoRes = systemManageDAO.NewsArticle_Insert(daoRequest, requestData.RequestID, out var newArticleID);
                    if (daoRes.ResponseCode != EResponseCode.SUCCESS.Id)
                    {
                        return Task.FromResult(responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage));
                    }

                    return Task.FromResult(responseData.returnData(new NewsArticle_Insert_ResponseData { NewArticleID = newArticleID }, daoRes.ResponseCode, daoRes.ResponseMessage));
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                    return Task.FromResult(responseData.returnData(EResponseCode.EXCEPTION_DATABASE, EResponseCode.EXCEPTION.Name));
                }
            }
            catch (OperationCanceledException ex)
            {
                var completionSource = new TaskCompletionSource<DataResponsive<NewsArticle_Insert_ResponseData>>();
                completionSource.SetCanceled(ex.CancellationToken);
                return completionSource.Task;
            }
            catch (Exception ex)
            {
                return Task.FromException<DataResponsive<NewsArticle_Insert_ResponseData>>(ex);
            }
        }

        public Task<DataResponsive> NewsArticle_Update(NewsArticleUpdate_RequestData requestData)
        {
            try
            {
                var responseData = new DataResponsive();
                try
                {
                    var updatedBy = string.IsNullOrWhiteSpace(requestData.UpdatedBy) ? null : requestData.UpdatedBy.Trim();
                    if (requestData.ArticleID <= 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (requestData.Title != null && string.IsNullOrWhiteSpace(requestData.Title))
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (requestData.Title != null && requestData.Title.Length > 300)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (requestData.SubTag != null && requestData.SubTag.Length > 100)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (requestData.CategoryID.HasValue && requestData.CategoryID.Value != -1 && requestData.CategoryID.Value <= 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (requestData.Status != null && requestData.Status != "ACTIVE" && requestData.Status != "HIDDEN")
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (updatedBy != null && updatedBy.Length > 50)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    var daoRequest = new NewsArticleUpdate_DbReq
                    {
                        ArticleID = requestData.ArticleID,
                        Title = requestData.Title,
                        SubTag = requestData.SubTag,
                        Description = requestData.Description,
                        CategoryID = requestData.CategoryID,
                        ThumbnailUrl = requestData.ThumbnailUrl,
                        ContentHTML = requestData.ContentHTML == null ? null : ContentSecurity.SanitizeHtml(requestData.ContentHTML),
                        PublishedAt = requestData.PublishedAt,
                        Status = requestData.Status,
                        Slug = requestData.Slug,
                        SeoTitle = requestData.SeoTitle,
                        SeoDescription = requestData.SeoDescription,
                        SeoKeyword = requestData.SeoKeyword,
                        SeoImage = requestData.SeoImage,
                        UpdatedBy = updatedBy
                    };
                    var daoRes = systemManageDAO.NewsArticle_Update(daoRequest, requestData.RequestID);
                    return Task.FromResult(responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage));
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                    return Task.FromResult(responseData.returnData(EResponseCode.EXCEPTION_DATABASE, EResponseCode.EXCEPTION.Name));
                }
            }
            catch (OperationCanceledException ex)
            {
                var completionSource = new TaskCompletionSource<DataResponsive>();
                completionSource.SetCanceled(ex.CancellationToken);
                return completionSource.Task;
            }
            catch (Exception ex)
            {
                return Task.FromException<DataResponsive>(ex);
            }
        }

        public Task<DataResponsive> NewsArticle_ToggleStatus(NewsArticleToggleStatus_RequestData requestData)
        {
            try
            {
                var responseData = new DataResponsive();
                try
                {
                    var updatedBy = string.IsNullOrWhiteSpace(requestData.UpdatedBy) ? null : requestData.UpdatedBy.Trim();
                    if (requestData.ArticleID <= 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (updatedBy != null && updatedBy.Length > 50)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    var daoRes = systemManageDAO.NewsArticle_ToggleStatus(requestData.ArticleID, updatedBy, requestData.RequestID);
                    return Task.FromResult(responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage));
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                    return Task.FromResult(responseData.returnData(EResponseCode.EXCEPTION_DATABASE, EResponseCode.EXCEPTION.Name));
                }
            }
            catch (OperationCanceledException ex)
            {
                var completionSource = new TaskCompletionSource<DataResponsive>();
                completionSource.SetCanceled(ex.CancellationToken);
                return completionSource.Task;
            }
            catch (Exception ex)
            {
                return Task.FromException<DataResponsive>(ex);
            }
        }

        public Task<DataResponsive> NewsArticle_Delete(NewsArticleDelete_RequestData requestData)
        {
            try
            {
                var responseData = new DataResponsive();
                try
                {
                    var deletedBy = string.IsNullOrWhiteSpace(requestData.DeletedBy) ? null : requestData.DeletedBy.Trim();
                    if (requestData.ArticleID <= 0)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    if (deletedBy != null && deletedBy.Length > 50)
                    {
                        return Task.FromResult(responseData.returnData(EResponseCode.FAIL, EResponseCode.INPUT_EMPTY_OR_INVALID.Name));
                    }

                    var daoRes = systemManageDAO.NewsArticle_Delete(requestData.ArticleID, deletedBy, requestData.RequestID);
                    return Task.FromResult(responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage));
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                    return Task.FromResult(responseData.returnData(EResponseCode.EXCEPTION_DATABASE, EResponseCode.EXCEPTION.Name));
                }
            }
            catch (OperationCanceledException ex)
            {
                var completionSource = new TaskCompletionSource<DataResponsive>();
                completionSource.SetCanceled(ex.CancellationToken);
                return completionSource.Task;
            }
            catch (Exception ex)
            {
                return Task.FromException<DataResponsive>(ex);
            }
        }
        #endregion

    }
}
