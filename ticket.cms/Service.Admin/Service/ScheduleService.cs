using APIClient.LibraryAPIs.APIClient;
using APIClient.LibraryAPIs.IAPIClient;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Hangfire;
using Microsoft.Extensions.Configuration;
using Lib.Redis;
using Lib.Utils;
using Lib.Utils.Attributes;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Model.Admin;
using Model.Admin.Enums;
using Service.Admin.IService;
using System;
using System.Collections.Generic;
using System.Security.Cryptography.Pkcs;
using System.Text;
using System.Text.Json;
using static APIClient.LibraryAPIs.Models.ClientRequest.LibraryAPIs;
using static APIClient.LibraryAPIs.Models.ClientResponse.LibraryAPIs;
using static Lib.Utils.Enum.Enums;

namespace Service.Admin.Service
{

    public class ScheduleService : IScheduleService
    {
        private readonly IScheduleDAO scheduleDAO;
        private readonly IServiceRedis cache;
        private readonly IOrderDAO orderDAO;
        private readonly ISendOTPClient sendOTPClient;
        private readonly IContactDAO contactDAO;

        public ScheduleService(IScheduleDAO scheduleDAO, IServiceRedis cache, IOrderDAO orderDAO, ISendOTPClient sendOTPClient, IContactDAO contactDAO)
        {
            this.scheduleDAO = scheduleDAO;
            this.cache = cache;
            this.orderDAO = orderDAO;
            this.sendOTPClient = sendOTPClient;
            this.contactDAO = contactDAO;
        }

        private DataResponsive HandleEmptyResponse(ScheduleActionResponse daoRes)
        {
            var responseData = new DataResponsive();
            if (daoRes.ResponseCode > 0)
            {
                responseData.returnData(EResponseCode.SUCCESS, daoRes.ResponseMessage);
            }
            else
            {
                responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
            }
            return responseData;
        }

        public async Task<DataResponsive> CancelSchedule(ScheduleCancel_RequestData requestData)
        {
            try
            {
                var daoReq = new CancelScheduleRequest { ScheduleId = requestData.ScheduleId, CancelReason = requestData.CancelReason, ModifiedBy = requestData.ModifiedBy };
                return HandleEmptyResponse(scheduleDAO.CancelSchedule(daoReq));
            }
            catch (Exception ex) { NLogLogger.PublishException(ex); return new DataResponsive().returnData(EResponseCode.EXCEPTION); }
        }

        [LogParameter(WriteLogFull = true)]
        public Task<DataResponsive> ChangeStatus(ScheduleChangeStatus_RequestData requestData)
        {
            var responseData = new DataResponsive();
            try
            {
                if (requestData.ScheduleID <= 0)
                {
                    return Task.FromResult(responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
                }
                if (requestData.Status != "OPEN_SALE" && requestData.Status != "PAUSED" && requestData.Status != "CANCELED")
                {
                    return Task.FromResult(responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Trạng thái không hợp lệ"));
                }
                if (requestData.Status == "CANCELED" && string.IsNullOrWhiteSpace(requestData.CancelReason))
                {
                    return Task.FromResult(responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Yêu cầu lý do hủy lịch diễn"));
                }
                var localResult = scheduleDAO.ChangeStatus(new ChangeScheduleStatusRequest
                {
                    ScheduleID = requestData.ScheduleID,
                    Status = requestData.Status,
                    CancelReason = requestData.CancelReason,
                    ModifiedBy = requestData.ModifiedBy
                });
                return Task.FromResult(responseData.returnData((int)localResult.ResponseCode, localResult.ResponseMessage));
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Task.FromResult(responseData.returnData(EResponseCode.EXCEPTION));
            }
        }

        public async Task<DataResponsive> DeleteSchedule(ScheduleDelete_RequestData requestData)
        {
            try
            {
                var daoReq = new DeleteScheduleRequest { ScheduleId = requestData.ScheduleId, ModifiedBy = requestData.ModifiedBy };
                return HandleEmptyResponse(scheduleDAO.DeleteSchedule(daoReq));
            }
            catch (Exception ex) { NLogLogger.PublishException(ex); return new DataResponsive().returnData(EResponseCode.EXCEPTION); }
        }

        public async Task<DataResponsive<ScheduleGetById_ResponseData>> GetScheduleById(ScheduleGetById_RequestData requestData)
        {
            var responseData = new DataResponsive<ScheduleGetById_ResponseData>();
            try
            {
                var daoReq = new GetScheduleByIdRequest { ScheduleId = requestData.ScheduleId };
                var daoRes = scheduleDAO.GetScheduleById(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    var returnData = new ScheduleGetById_ResponseData
                    {
                        ScheduleInfo = daoRes.ScheduleInfo,
                        SeatPrices = daoRes.SeatPrices,
                        DynamicRules = daoRes.DynamicRules,
                        ActionLogs = daoRes.ActionLogs,
                        LockedSeats = daoRes.LockedSeats
                    };
                    returnData.ScheduleInfo.StartDate = returnData.ScheduleInfo.StartTime;
                    responseData.returnData(returnData, EResponseCode.SUCCESS, daoRes.ResponseMessage);
                }
                else responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                return responseData;
            }
            catch (Exception ex) { NLogLogger.PublishException(ex); responseData.returnData(EResponseCode.EXCEPTION); return responseData; }
        }

        public async Task<DataResponsive<ScheduleGetCalendar_ResponseData>> GetScheduleCalendar(ScheduleGetCalendar_RequestData requestData)
        {
            var responseData = new DataResponsive<ScheduleGetCalendar_ResponseData>();
            try
            {
                var daoReq = new GetScheduleCalendarRequest { Year = requestData.Year, Month = requestData.Month, ShowID = requestData.ShowID, HallId = requestData.HallId, Status = requestData.Status };
                var daoRes = scheduleDAO.GetScheduleCalendar(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    var returnData = new ScheduleGetCalendar_ResponseData { DailySummary = daoRes.DailySummary, FlatList = daoRes.FlatList };
                    responseData.returnData(returnData, EResponseCode.SUCCESS, daoRes.ResponseMessage);
                }
                else responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                return responseData;
            }
            catch (Exception ex) { NLogLogger.PublishException(ex); responseData.returnData(EResponseCode.EXCEPTION); return responseData; }
        }

        public async Task<DataResponsive<ScheduleGetList_ResponseData>> GetScheduleList(ScheduleGetList_RequestData requestData)
        {
            var responseData = new DataResponsive<ScheduleGetList_ResponseData>();
            try
            {
                var daoReq = new GetScheduleListRequest { ShowID = requestData.ShowID, HallId = requestData.HallId, Keyword = requestData.Keyword, Status = requestData.Status, FromDate = requestData.FromDate, ToDate = requestData.ToDate, PageIndex = requestData.PageIndex, PageSize = requestData.PageSize };
                var daoRes = scheduleDAO.GetScheduleList(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    var returnData = new ScheduleGetList_ResponseData { Schedules = daoRes.Schedules, TotalRecords = daoRes.TotalRecords, SalesSummary = daoRes.SalesSummary };
                    responseData.returnData(returnData, EResponseCode.SUCCESS, daoRes.ResponseMessage);
                }
                else responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                return responseData;
            }
            catch (Exception ex) { NLogLogger.PublishException(ex); responseData.returnData(EResponseCode.EXCEPTION); return responseData; }
        }

        public async Task<DataResponsive<ScheduleGetPriceHistory_ResponseData>> GetPriceHistory(ScheduleGetPriceHistory_RequestData requestData)
        {
            var responseData = new DataResponsive<ScheduleGetPriceHistory_ResponseData>();
            try
            {
                var daoReq = new GetSchedulePriceHistoryRequest { ScheduleId = requestData.ScheduleId, LogType = requestData.LogType };
                var daoRes = scheduleDAO.GetPriceHistory(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    var returnData = new ScheduleGetPriceHistory_ResponseData { Histories = daoRes.Histories };
                    responseData.returnData(returnData, EResponseCode.SUCCESS, daoRes.ResponseMessage);
                }
                else responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                return responseData;
            }
            catch (Exception ex) { NLogLogger.PublishException(ex); responseData.returnData(EResponseCode.EXCEPTION); return responseData; }
        }

        public async Task<DataResponsive<ScheduleInsert_ResponseData>> InsertSchedule(ScheduleInsert_RequestData requestData)
        {
            var responseData = new DataResponsive<ScheduleInsert_ResponseData>();
            try
            {
                if (requestData.OpenSaleTime > requestData.CloseSaleTime)
                {
                    return responseData.returnData(EResponseCode.FAIL, "Thời gian mở bán không được sau giờ đóng bán");
                }
                var daoReq = new InsertScheduleRequest
                {
                    ShowID = requestData.ShowID, HallId = requestData.HallId, StartTime = requestData.StartTime,
                    EndTime = requestData.EndTime, OpenSaleTime = requestData.OpenSaleTime, CloseSaleTime = requestData.CloseSaleTime,
                    CheckInTime = Config.configuration.GetValue<bool>("Ticket:Local:Enabled") ? requestData.CheckInTime : requestData.CheckInTime ?? default(DateTime),
                    CheckInEndTime = requestData.CheckInEndTime, Duration = requestData.Duration,
                    ResponsibleStaff = requestData.ResponsibleStaff, Notes = requestData.Notes, CreatedBy = requestData.CreatedBy
                };
                var daoRes = scheduleDAO.InsertSchedule(daoReq);

                if (daoRes.ResponseCode <= 0)
                {
                    return responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                }


                var returnData = new ScheduleInsert_ResponseData { NewScheduleId = daoRes.NewScheduleId };
                _ = SetAutoUpdateStatus(daoRes.NewScheduleId);
                responseData.returnData(returnData, EResponseCode.SUCCESS, daoRes.ResponseMessage);
                return responseData;
            }
            catch (Exception ex) { NLogLogger.PublishException(ex); responseData.returnData(EResponseCode.EXCEPTION); return responseData; }
        }
        [LogParameter]
        public async Task<DataResponsive> LockSeats(ScheduleLockSeats_RequestData requestData)
        {
            try
            {
                if (requestData.ScheduleId <= 0 || string.IsNullOrWhiteSpace(requestData.SeatIdsJson))
                {
                    return new DataResponsive().returnData(EResponseCode.FAIL, "Danh sách ghế khóa không hợp lệ");
                }
                using var snapshot = JsonDocument.Parse(requestData.SeatIdsJson);
                if (snapshot.RootElement.ValueKind != JsonValueKind.Array)
                {
                    return new DataResponsive().returnData(EResponseCode.FAIL, "Danh sách ghế khóa phải là mảng ShowSeatID");
                }
                var seatIds = new HashSet<long>();
                foreach (var seat in snapshot.RootElement.EnumerateArray())
                {
                    long seatId;
                    var valid = seat.ValueKind == JsonValueKind.Number
                        ? seat.TryGetInt64(out seatId)
                        : long.TryParse(seat.ValueKind == JsonValueKind.String ? seat.GetString() : null,
                            System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out seatId);
                    if (!valid || seatId <= 0 || !seatIds.Add(seatId))
                    {
                        return new DataResponsive().returnData(EResponseCode.FAIL, "ShowSeatID phải là số nguyên dương và không trùng lặp");
                    }
                }
                // Always send the full desired snapshot, including [] to unlock all.
                requestData.SeatIdsJson = JsonSerializer.Serialize(seatIds);
                var daoReq = new LockSeatsRequest { ScheduleId = requestData.ScheduleId, SeatIdsJson = requestData.SeatIdsJson, LockReason = requestData.LockReason, LockedBy = requestData.LockedBy };
                return HandleEmptyResponse(scheduleDAO.LockSeats(daoReq));
            }
            catch (JsonException)
            {
                return new DataResponsive().returnData(EResponseCode.FAIL, "Danh sách ghế khóa không đúng định dạng JSON");
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return new DataResponsive().returnData(EResponseCode.EXCEPTION);
            }
        }
        [LogParameter]
        public async Task<DataResponsive> SetPrice(ScheduleSetPrice_RequestData requestData)
        {
            try
            {
                if (requestData.ScheduleId <= 0 || string.IsNullOrWhiteSpace(requestData.PriceJson))
                {
                    return new DataResponsive().returnData(EResponseCode.FAIL, "Chưa có dữ liệu giá hợp lệ để cập nhật");
                }
                using var prices = JsonDocument.Parse(requestData.PriceJson);
                if (prices.RootElement.ValueKind != JsonValueKind.Array || prices.RootElement.GetArrayLength() == 0)
                {
                    return new DataResponsive().returnData(EResponseCode.FAIL, "Chưa có ItemID hợp lệ để cập nhật giá");
                }
                var itemIds = new HashSet<long>();
                foreach (var item in prices.RootElement.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object
                        || !item.TryGetProperty("ItemID", out var identity) || identity.ValueKind != JsonValueKind.Number
                        || !identity.TryGetInt64(out var itemId) || itemId <= 0 || !itemIds.Add(itemId)
                        || !item.TryGetProperty("Price", out var amount) || amount.ValueKind != JsonValueKind.Number
                        || !amount.TryGetInt64(out var price) || price < 0)
                    {
                        return new DataResponsive().returnData(EResponseCode.FAIL, "ItemID hoặc giá không hợp lệ; giá phải là số nguyên không âm");
                    }
                }
                var scheduleInfoRes = scheduleDAO.GetScheduleById(new GetScheduleByIdRequest { ScheduleId = requestData.ScheduleId });
                if (scheduleInfoRes == null || scheduleInfoRes.ResponseCode <= 0)
                {
                    return new DataResponsive().returnData(EResponseCode.FAIL, "Không tìm thấy lịch diễn");
                }
                var scheduleInfo = scheduleInfoRes.ScheduleInfo;
                var daoReq = new SetSchedulePriceRequest { ScheduleId = requestData.ScheduleId, PriceJson = requestData.PriceJson, DynamicRuleIdsJson = requestData.DynamicRuleIdsJson, ModifiedBy = requestData.ModifiedBy };
                var responseData = HandleEmptyResponse(scheduleDAO.SetPrice(daoReq));
                await SetAutoUpdateStatus(requestData.ScheduleId);
                return responseData;
            }
            catch (JsonException)
            {
                return new DataResponsive().returnData(EResponseCode.FAIL, "Dữ liệu giá không đúng định dạng JSON");
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return new DataResponsive().returnData(EResponseCode.EXCEPTION);
            }
        }
        [LogParameter]
        public async Task<DataResponsive> UnlockSeats(ScheduleUnlockSeats_RequestData requestData)
        {
            try
            {
                var daoReq = new UnlockSeatsRequest { ScheduleId = requestData.ScheduleId, SeatIdsJson = requestData.SeatIdsJson, UnlockedBy = requestData.UnlockedBy };
                return HandleEmptyResponse(scheduleDAO.UnlockSeats(daoReq));
            }
            catch (Exception ex) { NLogLogger.PublishException(ex); return new DataResponsive().returnData(EResponseCode.EXCEPTION); }
        }

        [LogParameter]
        public async Task<DataResponsive> UpdateSchedule(ScheduleUpdate_RequestData requestData)
        {
            var responseData = new DataResponsive();
            try
            {
                if (requestData.OpenSaleTime > requestData.CloseSaleTime)
                {
                    return responseData.returnData(EResponseCode.FAIL, "Thời gian mở bán không được sau giờ đóng bán");
                }
                if (requestData.StartTime > requestData.EndTime)
                {
                    return responseData.returnData(EResponseCode.FAIL, "Thời gian kết thúc phải sau thời gian bắt đầu");
                }
                var daoReq = new UpdateScheduleRequest
                {
                    ScheduleId = requestData.ScheduleId,
                    HallId = requestData.HallId,
                    StartTime = requestData.StartTime,
                    EndTime = requestData.EndTime,
                    OpenSaleTime = requestData.OpenSaleTime,
                    CloseSaleTime = requestData.CloseSaleTime,
                    CheckInTime = requestData.CheckInTime,
                    CheckInEndTime = requestData.CheckInEndTime,
                    Duration = requestData.Duration,
                    ResponsibleStaff = requestData.ResponsibleStaff,
                    Notes = requestData.Notes,
                    ModifiedBy = requestData.ModifiedBy
                };
                var daoRes = scheduleDAO.UpdateSchedule(daoReq);
                await SetAutoUpdateStatus(requestData.ScheduleId);
                responseData = HandleEmptyResponse(daoRes);
                return responseData;
            }
            catch (Exception ex) { NLogLogger.PublishException(ex); return new DataResponsive().returnData(EResponseCode.EXCEPTION); }
        }

        [LogParameter]
        public async Task<DataResponsive> UpdateScheduleStatus(ScheduleUpdateStatus_RequestData requestData)
        {
            try
            {
                var daoReq = new UpdateScheduleStatusRequest
                {
                    ScheduleId = requestData.ScheduleId,
                    ModifiedBy = requestData.ModifiedBy,
                    CancelReason = requestData.CancelReason,
                    Status = requestData.Status,
                };
                return HandleEmptyResponse(scheduleDAO.UpdateScheduleStatus(daoReq));
            }
            catch (Exception ex) { NLogLogger.PublishException(ex); return new DataResponsive().returnData(EResponseCode.EXCEPTION); }
        }

        public async Task<DataResponsive<ScheduleGetSeatMapJson_ResponseData>> GetSeatMapJson(ScheduleGetSeatMapJson_RequestData requestData)
        {
            var responseData = new DataResponsive<ScheduleGetSeatMapJson_ResponseData>();
            try
            {
                var daoReq = new GetSeatMapJsonRequest { ScheduleId = requestData.ScheduleId };
                var daoRes = scheduleDAO.GetSeatMapJson(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    var returnData = new ScheduleGetSeatMapJson_ResponseData
                    {
                        BackgroundImageUrl = daoRes.BackgroundImageUrl,
                        Seats = daoRes.Seats
                    };
                    responseData.returnData(returnData, EResponseCode.SUCCESS, daoRes.ResponseMessage);
                }
                else responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                return responseData;
            }
            catch (Exception ex) { NLogLogger.PublishException(ex); responseData.returnData(EResponseCode.EXCEPTION); return responseData; }
        }

        public async Task SetAutoUpdateStatus(int scheduleId)
        {
            // The isolated local profile keeps Hangfire workers disabled; status refresh is explicit.
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                return;
            }
            try
            {
                var scheduleInfoRes = scheduleDAO.GetScheduleById(new GetScheduleByIdRequest { ScheduleId = scheduleId });
                NLogLogger.LogInfo($"scheduleInfoRes: {scheduleInfoRes.ObjectToString()}");
                if (scheduleInfoRes == null || scheduleInfoRes.ResponseCode <= 0)
                {
                    NLogLogger.LogInfo($"Không tìm thấy lịch diễn có ID: {scheduleId}");
                    return;
                }
                var scheduleInfo = scheduleInfoRes.ScheduleInfo;
                var redisKeyOpenSale = $"JobOpenSaleSchedule_{scheduleInfo.ScheduleId}";
                var jobIDOpenSale = await cache.StringGetAsync(redisKeyOpenSale);
                if (!string.IsNullOrEmpty(jobIDOpenSale))
                {
                    BackgroundJob.Delete(jobIDOpenSale);
                }
                var redisKeyCloseSale = $"JobCloseSaleSchedule_{scheduleInfo.ScheduleId}";
                var jobIDCloseSale = await cache.StringGetAsync(redisKeyCloseSale);
                if (!string.IsNullOrEmpty(jobIDCloseSale))
                {
                    BackgroundJob.Delete(jobIDCloseSale);
                }
                var redisKeyStart = $"JobStartSchedule_{scheduleInfo.ScheduleId}";
                var jobIDStart = await cache.StringGetAsync(redisKeyStart);
                if (!string.IsNullOrEmpty(jobIDStart))
                {
                    BackgroundJob.Delete(jobIDStart);
                }
                var redisKeyEnd = $"JobEndSchedule_{scheduleInfo.ScheduleId}";
                var jobIDEnd = await cache.StringGetAsync(redisKeyEnd);
                if (!string.IsNullOrEmpty(jobIDEnd))
                {
                    BackgroundJob.Delete(jobIDEnd);
                }

                #region Thời gian mở bán
                if (scheduleInfo.OpenSaleTime > DateTime.Now)
                {

                    var timeDelay = (scheduleInfo.OpenSaleTime - DateTime.Now) ?? TimeSpan.Zero;
                    jobIDOpenSale = BackgroundJob.Schedule(() => AutoUpdateStatus(redisKeyOpenSale), timeDelay);
                    _ = cache.StringSetAsync(redisKeyOpenSale, jobIDOpenSale, timeDelay);
                }
                else
                {
                    AutoUpdateStatus(redisKeyOpenSale);
                }
                #endregion

                #region Thời gian đóng bán
                if (scheduleInfo.CloseSaleTime > DateTime.Now)
                {
                    var timeDelay = (scheduleInfo.CloseSaleTime - DateTime.Now) ?? TimeSpan.Zero;
                    jobIDCloseSale = BackgroundJob.Schedule(() => AutoUpdateStatus(redisKeyCloseSale), timeDelay);
                    _ = cache.StringSetAsync(redisKeyCloseSale, jobIDCloseSale, timeDelay);
                }
                else
                {
                    AutoUpdateStatus(redisKeyCloseSale);
                }
                #endregion

                #region Thời gian bắt đầu
                if (scheduleInfo.StartTime > DateTime.Now)
                {
                    var timeDelay = (scheduleInfo.StartTime - DateTime.Now);
                    jobIDStart = BackgroundJob.Schedule(() => AutoUpdateStatus(redisKeyStart), timeDelay);
                    _ = cache.StringSetAsync(redisKeyStart, jobIDStart, timeDelay);
                }
                else
                {
                    AutoUpdateStatus(redisKeyStart);
                }
                #endregion

                #region Thời gian kết thúc
                if (scheduleInfo.EndTime > DateTime.Now)
                {
                    var timeDelay = (scheduleInfo.EndTime - DateTime.Now) ?? TimeSpan.Zero;
                    jobIDEnd = BackgroundJob.Schedule(() => AutoUpdateStatus(redisKeyEnd), timeDelay);
                    _ = cache.StringSetAsync(redisKeyEnd, jobIDEnd, timeDelay);
                }
                else
                {
                    AutoUpdateStatus(redisKeyEnd);
                }

                #endregion
                return;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return;
            }
        }

        public void AutoUpdateStatus(string id = "")
        {
            try
            {
                scheduleDAO.AutoUpdateStatus();
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
        }

        public async Task<DataResponsive<ScheduleGetItemsForSale_ResponseData>> GetItemsForSaleBySchedule(ScheduleGetItemsForSale_RequestData requestData)
        {
            var response = new DataResponsive<ScheduleGetItemsForSale_ResponseData>
            {
                Data = new ScheduleGetItemsForSale_ResponseData()
            };

            var reqDAO = new GetItemsForSaleByScheduleRequest
            {
                ScheduleId = requestData.ScheduleId
            };

            var resDAO = scheduleDAO.GetItemsForSaleBySchedule(reqDAO);
            // The existing HTTP envelope exposes an Int32 code; reject values it cannot represent.
            if (resDAO.ResponseCode < int.MinValue || resDAO.ResponseCode > int.MaxValue)
            {
                return response.returnData(EResponseCode.EXCEPTION, "Mã kết quả DB vượt phạm vi hợp đồng API", resDAO.ResponseCode.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            response.ResponseCode = checked((int)resDAO.ResponseCode);
            response.Description = resDAO.ResponseMessage;

            if (resDAO.ResponseCode > 0)
            {
                response.Data.Items = resDAO.Items ?? new List<ItemForSaleDto>();
            }

            return response;
        }
    }
}
