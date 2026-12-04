using System;
using System.Globalization;
using System.Threading.Tasks;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.Admin;
using Service.Admin.IService;

namespace Service.Admin.Service
{
    public class VoucherService : IVoucherService
    {
        private readonly IVoucherDAO _voucherDAO;

        public VoucherService(IVoucherDAO voucherDAO)
        {
            _voucherDAO = voucherDAO;
        }

        public Task<DataResponsive<VoucherGetListResponseModel>> GetList(VoucherGetListRequestModel requestData)
        {
            var responseData = new DataResponsive<VoucherGetListResponseModel>();
            var returnData = new VoucherGetListResponseModel();
            NLogLogger.LogInfo("VoucherService.GetList request");

            try
            {
                var reqDto = new VoucherGetListRequest
                {
                    Keyword = requestData.Keyword,
                    FromDate = requestData.FromDate,
                    ToDate = requestData.ToDate,
                    DiscountType = string.IsNullOrEmpty(requestData.DiscountType) ? "ALL" : requestData.DiscountType,
                    Status = string.IsNullOrEmpty(requestData.Status) ? "ALL" : requestData.Status,
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                };

                var daoRes = _voucherDAO.GetList(reqDto);

                if (daoRes.Vouchers != null)
                {
                    foreach (var item in daoRes.Vouchers)
                    {
                        returnData.Vouchers.Add(new VoucherViewModel
                        {
                            STT = item.STT,
                            VoucherID = item.VoucherID,
                            VoucherName = item.VoucherName,
                            VoucherCode = item.VoucherCode,
                            TimeRangeDisplay = item.TimeRangeDisplay,
                            StartTime = item.StartTime,
                            EndTime = item.EndTime,
                            DiscountTypeLabel = item.DiscountTypeLabel,
                            DiscountType = item.DiscountType,
                            DiscountValue = item.DiscountValue,
                            DiscountValueDisplay = item.DiscountValueDisplay,
                            MinOrderAmount = item.MinOrderAmount,
                            MaxDiscountAmount = item.MaxDiscountAmount,
                            MaxDiscountAmountDisplay = item.MaxDiscountAmountDisplay,
                            UsageCount = item.UsageCount,
                            TotalQuantity = item.TotalQuantity,
                            UsageDisplay = item.UsageDisplay,
                            DailyLimit = item.DailyLimit,
                            DailyLimitDisplay = item.DailyLimitDisplay,
                            MaxUsagePerUser = item.MaxUsagePerUser,
                            ApplicableSchedules = item.ApplicableSchedules,
                            TargetAudienceJson = item.TargetAudienceJson,
                            TargetAudience = item.TargetAudience,
                            TargetAudienceLabel = item.TargetAudienceLabel,
                            Status = item.Status,
                            StatusLabel = item.StatusLabel,
                            IsVisible = item.IsVisible,
                            Description = item.Description,
                            CreatedBy = item.CreatedBy,
                            CreatedAt = item.CreatedAt,
                            UpdatedBy = item.UpdatedBy,
                            UpdatedAt = item.UpdatedAt,
                            CanEdit = item.CanEdit,
                            CanViewStats = item.CanViewStats,
                            CanChangeStatus = item.CanChangeStatus,
                            CanDelete = item.CanDelete,
                            CanStop = item.CanStop
                        });
                    }
                }
                returnData.TotalRecords = daoRes.TotalRecords;
                responseData.returnData(returnData, EResponseCode.SUCCESS);

            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<VoucherGetByIdResponseModel>> GetById(long voucherId)
        {
            var responseData = new DataResponsive<VoucherGetByIdResponseModel>();
            var returnData = new VoucherGetByIdResponseModel();
            NLogLogger.LogInfo($"VoucherService.GetById request: {voucherId}");

            try
            {
                var daoRes = _voucherDAO.GetById(voucherId);
                if (daoRes.ResponseCode == 1 && daoRes.Data != null && daoRes.Data.VoucherID > 0)
                {
                    returnData.Data = new VoucherDetailViewModel
                    {
                        VoucherID = daoRes.Data.VoucherID,
                        VoucherCode = daoRes.Data.VoucherCode,
                        VoucherName = daoRes.Data.VoucherName,
                        DiscountType = daoRes.Data.DiscountType,
                        DiscountValue = daoRes.Data.DiscountValue,
                        MaxDiscountAmount = daoRes.Data.MaxDiscountAmount,
                        MinOrderAmount = daoRes.Data.MinOrderAmount,
                        StartTime = daoRes.Data.StartTime,
                        EndTime = daoRes.Data.EndTime,
                        StartDate = daoRes.Data.StartDate,
                        StartTimeOfDay = daoRes.Data.StartTimeOfDay,
                        EndDate = daoRes.Data.EndDate,
                        EndTimeOfDay = daoRes.Data.EndTimeOfDay,
                        DailyLimit = daoRes.Data.DailyLimit,
                        TotalQuantity = daoRes.Data.TotalQuantity,
                        UsageCount = daoRes.Data.UsageCount,
                        MaxUsagePerUser = daoRes.Data.MaxUsagePerUser,
                        MaxUsagePerUserDaily = daoRes.Data.MaxUsagePerUserDaily,
                        ApplicableSchedules = daoRes.Data.ApplicableSchedules,
                        TargetAudience = daoRes.Data.TargetAudience,
                        TargetAudienceJson = daoRes.Data.TargetAudienceJson,
                        ExcludedAudienceJson = daoRes.Data.ExcludedAudienceJson,
                        TimeSlotsJson = daoRes.Data.TimeSlotsJson,
                        IsActive = daoRes.Data.IsActive,
                        Status = daoRes.Data.Status,
                        IsVisible = daoRes.Data.IsVisible,
                        Description = daoRes.Data.Description,
                        TargetAudienceLabel = daoRes.Data.TargetAudienceLabel,
                        TotalIncludeMembers = daoRes.Data.TotalIncludeMembers,
                        TotalExcludeMembers = daoRes.Data.TotalExcludeMembers,
                        CreatedBy = daoRes.Data.CreatedBy,
                        CreatedAt = daoRes.Data.CreatedAt,
                        UpdatedBy = daoRes.Data.UpdatedBy,
                        UpdatedAt = daoRes.Data.UpdatedAt
                    };
                    responseData.returnData(returnData, EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<VoucherGetUsageHistoryResponseModel>> GetUsageHistory(VoucherGetUsageHistoryRequestModel requestData)
        {
            var responseData = new DataResponsive<VoucherGetUsageHistoryResponseModel>();
            var returnData = new VoucherGetUsageHistoryResponseModel();
            NLogLogger.LogInfo("VoucherService.GetUsageHistory request");

            try
            {
                var reqDto = new VoucherGetUsageHistoryRequest
                {
                    VoucherID = requestData.VoucherID,
                    Keyword = requestData.Keyword,
                    OrderStatus = string.IsNullOrEmpty(requestData.OrderStatus) ? "ALL" : requestData.OrderStatus,
                    FromDate = requestData.FromDate,
                    ToDate = requestData.ToDate,
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                };

                var daoRes = _voucherDAO.GetUsageHistory(reqDto);

                if (daoRes.ResponseCode == 1)
                {
                    if (daoRes.Stats != null && (daoRes.Stats.VoucherID > 0 || !string.IsNullOrEmpty(daoRes.Stats.VoucherCode)))
                    {
                        returnData.Stats = new VoucherStatsViewModel
                        {
                            VoucherID = daoRes.Stats.VoucherID,
                            VoucherCode = daoRes.Stats.VoucherCode,
                            VoucherName = daoRes.Stats.VoucherName,
                            UsedQuantity = daoRes.Stats.UsedQuantity,
                            TotalQuantity = daoRes.Stats.TotalQuantity,
                            UsedQuantityDisplay = daoRes.Stats.UsedQuantityDisplay,
                            DistinctUsersCount = daoRes.Stats.DistinctUsersCount,
                            TransactionCount = daoRes.Stats.TransactionCount,
                            TotalTransactionAmount = daoRes.Stats.TotalTransactionAmount,
                            TotalTransactionAmountDisplay = string.IsNullOrEmpty(daoRes.Stats.TotalTransactionAmountDisplay) ? daoRes.Stats.TotalTransactionAmount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " đ" : daoRes.Stats.TotalTransactionAmountDisplay,
                            TotalDiscountAmount = daoRes.Stats.TotalDiscountAmount,
                            TotalDiscountAmountDisplay = string.IsNullOrEmpty(daoRes.Stats.TotalDiscountAmountDisplay) ? daoRes.Stats.TotalDiscountAmount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " đ" : daoRes.Stats.TotalDiscountAmountDisplay
                        };
                    }

                    if (daoRes.Usages != null)
                    {
                        foreach (var item in daoRes.Usages)
                        {
                            returnData.Usages.Add(new VoucherUsageViewModel
                            {
                                STT = item.STT,
                                VoucherUsageID = item.VoucherUsageID,
                                UsedAtDisplay = item.UsedAtDisplay,
                                UsedAt = item.UsedAt,
                                TransCode_Gateway = item.TransCode_Gateway,
                                OrderCode = item.OrderCode,
                                OrderID = item.OrderID,
                                WebOrderId = item.WebOrderId,
                                CustomerName = item.CustomerName,
                                CustomerPhone = item.CustomerPhone,
                                CustomerEmail = item.CustomerEmail,
                                CustomerAccountDisplay = item.CustomerAccountDisplay,
                                PaymentMethod = item.PaymentMethod,
                                ShowSchedule = item.ShowSchedule,
                                ShowName = item.ShowName,
                                StartTime = item.StartTime,
                                TotalAmount = item.TotalAmount,
                                TotalAmountDisplay = string.IsNullOrEmpty(item.TotalAmountDisplay) ? item.TotalAmount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " đ" : item.TotalAmountDisplay,
                                DiscountAmount = item.DiscountAmount,
                                DiscountAmountDisplay = string.IsNullOrEmpty(item.DiscountAmountDisplay) ? item.DiscountAmount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " đ" : item.DiscountAmountDisplay,
                                VoucherCode = item.VoucherCode,
                                VoucherName = item.VoucherName,
                                OrderStatus = item.OrderStatus,
                                OrderStatusLabel = item.OrderStatusLabel,
                                CreatedBy = item.CreatedBy
                            });
                        }
                    }
                    
                    returnData.TotalRecords = daoRes.TotalRecords;
                    responseData.returnData(returnData, EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            return Task.FromResult(responseData);
        }

        public Task<DataResponsive> ChangeStatus(VoucherChangeStatusRequestModel requestData, string updatedBy)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"VoucherService.ChangeStatus request: {requestData.VoucherID}");

            try
            {
                var reqDto = new VoucherChangeStatusRequest
                {
                    VoucherID = requestData.VoucherID,
                    Status = requestData.Status,
                    UpdatedBy = updatedBy
                };

                var daoRes = _voucherDAO.ChangeStatus(reqDto);
                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            return Task.FromResult(responseData);
        }

        public Task<DataResponsive> Delete(VoucherDeleteRequestModel requestData, string deletedBy)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"VoucherService.Delete request: {requestData.VoucherID}");

            try
            {
                var reqDto = new VoucherDeleteRequest
                {
                    VoucherID = requestData.VoucherID,
                    DeletedBy = deletedBy
                };

                var daoRes = _voucherDAO.Delete(reqDto);
                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            return Task.FromResult(responseData);
        }

        public Task<DataResponsive> Save(VoucherSaveRequestModel requestData, string userAction)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"VoucherService.Save request: {requestData.VoucherID}");

            try
            {
                var reqDto = new VoucherSaveRequest
                {
                    VoucherID = requestData.VoucherID,
                    VoucherCode = requestData.VoucherCode,
                    VoucherName = requestData.VoucherName,
                    DiscountType = requestData.DiscountType,
                    DiscountValue = requestData.DiscountValue,
                    MaxDiscountAmount = requestData.MaxDiscountAmount,
                    MinOrderAmount = requestData.MinOrderAmount,
                    StartTime = requestData.StartTime,
                    EndTime = requestData.EndTime,
                    TimeSlotsJson = requestData.TimeSlotsJson,
                    DailyLimit = requestData.DailyLimit,
                    MaxUsage = requestData.MaxUsage,
                    MaxUsagePerUser = requestData.MaxUsagePerUser,
                    MaxUsagePerUserDaily = requestData.MaxUsagePerUserDaily,
                    TargetAudience = requestData.TargetAudience,
                    TargetAudienceJson = requestData.TargetAudienceJson,
                    ExcludedAudienceJson = requestData.ExcludedAudienceJson,
                    ApplicableSchedules = requestData.ApplicableSchedules,
                    IsActive = requestData.IsActive,
                    IsVisible = requestData.IsVisible,
                    Description = requestData.Description,
                    UserAction = userAction
                };

                var daoRes = _voucherDAO.Save(reqDto, out long newVoucherId);
                
                // If needed, newVoucherId can be appended to responseMessage or returned via a different model
                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            return Task.FromResult(responseData);
        }

        public Task<DataResponsive> ToggleVisible(VoucherToggleVisibleRequestModel requestData, string updatedBy)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"VoucherService.ToggleVisible request: {requestData.VoucherID}");

            try
            {
                var reqDto = new VoucherToggleVisibleRequest
                {
                    VoucherID = requestData.VoucherID,
                    IsVisible = requestData.IsVisible,
                    UpdatedBy = updatedBy
                };

                var daoRes = _voucherDAO.ToggleVisible(reqDto);
                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<VoucherGetAudienceMembersResponseModel>> GetAudienceMembers(VoucherGetAudienceMembersRequestModel requestData)
        {
            var responseData = new DataResponsive<VoucherGetAudienceMembersResponseModel>();
            var returnData = new VoucherGetAudienceMembersResponseModel();
            NLogLogger.LogInfo($"VoucherService.GetAudienceMembers request: {requestData.VoucherID}");

            try
            {
                var reqDto = new VoucherGetAudienceMembersRequest
                {
                    VoucherID = requestData.VoucherID,
                    MemberType = string.IsNullOrEmpty(requestData.MemberType) ? "ALL" : requestData.MemberType,
                    Keyword = requestData.Keyword,
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                };

                Console.WriteLine($"\n=======================================================");
                Console.WriteLine($"[DB_DEBUG] GOI STORED PROCEDURE: CMS_SP_Voucher_GetAudienceMembers");
                Console.WriteLine($"[DB_DEBUG] THAM SO TRUYEN VAO:");
                Console.WriteLine($"           p_VoucherID  = {reqDto.VoucherID}");
                Console.WriteLine($"           p_MemberType = '{reqDto.MemberType}'");
                Console.WriteLine($"           p_Keyword    = '{(string.IsNullOrEmpty(reqDto.Keyword) ? "NULL (Khong truyen)" : reqDto.Keyword)}'");
                Console.WriteLine($"=======================================================\n");

                var daoRes = _voucherDAO.GetAudienceMembers(reqDto);

                if (daoRes.ResponseCode == 1)
                {
                    if (daoRes.Members != null)
                    {
                        foreach (var item in daoRes.Members)
                        {
                            returnData.Members.Add(new VoucherAudienceMemberViewModel
                            {
                                STT = item.STT,
                                MemberID = item.MemberID,
                                VoucherID = item.VoucherID,
                                MemberType = item.MemberType,
                                MemberTypeLabel = item.MemberTypeLabel,
                                AccountIdentifier = item.AccountIdentifier,
                                CreatedAt = item.CreatedAt
                            });
                        }
                    }
                    returnData.TotalRecords = daoRes.TotalRecords;
                    responseData.returnData(returnData, EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            return Task.FromResult(responseData);
        }
    }
}
