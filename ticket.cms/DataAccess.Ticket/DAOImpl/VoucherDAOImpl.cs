using System;
using System.Collections.Generic;
using System.Linq;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using MySqlConnector;
using MySQLHelpers;
using Microsoft.Extensions.Configuration;

namespace DataAccess.Ticket.DAOImpl
{
    public class VoucherDAOImpl : IVoucherDAO
    {
        private readonly IMySQLHelper dbHelper;

        public VoucherDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            dbHelper = dBHelperFactory.GetOrAddDBHelper(
                "Ticket",
                ConnectionString.ResolveLocal("Ticket"));
        }

        public BaseActionResponse ChangeStatus(VoucherChangeStatusRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_VoucherID", requestData.VoucherID)
                .AddInput("p_Status", string.IsNullOrEmpty(requestData.Status) ? (object)DBNull.Value : requestData.Status)
                .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Voucher_ChangeStatus", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public BaseActionResponse Delete(VoucherDeleteRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_VoucherID", requestData.VoucherID)
                .AddInput("p_DeletedBy", requestData.DeletedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Voucher_Delete", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public VoucherGetByIdResponse GetById(long voucherId)
        {
            var response = new VoucherGetByIdResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_VoucherID", voucherId)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var data = dbHelper.GetInstanceSP<VoucherDetailDto>("CMS_SP_Voucher_GetById", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            
            if (data != null)
            {
                response.Data = data;
            }
            
            return response;
        }

        public VoucherGetListResponse GetList(VoucherGetListRequest requestData)
        {
            var response = new VoucherGetListResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Keyword", string.IsNullOrEmpty(requestData.Keyword) ? (object)DBNull.Value : requestData.Keyword)
                .AddInput("p_FromDate", requestData.FromDate.HasValue ? (object)requestData.FromDate.Value : DBNull.Value)
                .AddInput("p_ToDate", requestData.ToDate.HasValue ? (object)requestData.ToDate.Value : DBNull.Value)
                .AddInput("p_DiscountType", requestData.DiscountType)
                .AddInput("p_Status", string.IsNullOrEmpty(requestData.Status) ? (object)DBNull.Value : requestData.Status)
                .AddInput("p_PageIndex", requestData.PageIndex)
                .AddInput("p_PageSize", requestData.PageSize)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var dataList = dbHelper.GetListSP<VoucherDto>("CMS_SP_Voucher_GetList", pars);
            response.Vouchers = dataList ?? new List<VoucherDto>();

            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public VoucherGetUsageHistoryResponse GetUsageHistory(VoucherGetUsageHistoryRequest requestData)
        {
            var response = new VoucherGetUsageHistoryResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_VoucherID", requestData.VoucherID.HasValue && requestData.VoucherID.Value > 0 ? (object)requestData.VoucherID.Value : DBNull.Value)
                .AddInput("p_Keyword", string.IsNullOrEmpty(requestData.Keyword) ? (object)DBNull.Value : requestData.Keyword)
                .AddInput("p_OrderStatus", requestData.OrderStatus)
                .AddInput("p_FromDate", requestData.FromDate.HasValue ? (object)requestData.FromDate.Value : DBNull.Value)
                .AddInput("p_ToDate", requestData.ToDate.HasValue ? (object)requestData.ToDate.Value : DBNull.Value)
                .AddInput("p_PageIndex", requestData.PageIndex)
                .AddInput("p_PageSize", requestData.PageSize)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            // Depending on VoucherID, RS count changes. Pass a generous list of types to map.
            if (Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") == true)
            {
                var localResults = dbHelper.GetMultipleListsSP("CMS_SP_Voucher_GetUsageHistory", pars, typeof(VoucherStatsDto), typeof(VoucherUsageDto));
                response.Stats = localResults?.ElementAtOrDefault(0) is IEnumerable<VoucherStatsDto> stats ? stats.SingleOrDefault() ?? new VoucherStatsDto() : new VoucherStatsDto();
                response.Usages = localResults?.ElementAtOrDefault(1) is IEnumerable<VoucherUsageDto> usages ? usages.ToList() : [];
                response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
                return response;
            }

            var results = dbHelper.GetMultipleListsSP("CMS_SP_Voucher_GetUsageHistory", pars,
                typeof(VoucherStatsDto), // RS1 (Stats) or (OrderID list)
                typeof(object), // RS2
                typeof(object), // RS3
                typeof(object), // RS4
                typeof(object), // RS5
                typeof(VoucherUsageDto), // RS6 (List if ID=0)
                typeof(VoucherUsageDto), // RS7 (List if ID>0)
                typeof(VoucherUsageDto), // RS8
                typeof(VoucherUsageDto)  // RS9
            );

            if (results != null)
            {
                if (requestData.VoucherID.HasValue && requestData.VoucherID.Value > 0)
                {
                    if (results.Count >= 1 && results[0] is List<VoucherStatsDto> stats && stats.Count > 0)
                    {
                        // Safely check if it's really the stats by checking a specific property that wouldn't map by accident
                        if (stats[0].TotalTransactionAmount > 0 || stats[0].TotalQuantity > 0 || !string.IsNullOrEmpty(stats[0].VoucherCode))
                        {
                            response.Stats = stats[0];
                        }
                    }
                }

                // Find the list that actually has VoucherUsageDto data by checking STT or VoucherUsageID
                var usagesList = results.OfType<List<VoucherUsageDto>>().FirstOrDefault(l => l != null && l.Count > 0 && (!string.IsNullOrEmpty(l[0].STT) || l[0].VoucherUsageID > 0));
                if (usagesList != null)
                {
                    response.Usages = usagesList;
                }
            }

            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public BaseActionResponse Save(VoucherSaveRequest requestData, out long newVoucherId)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInputOutput("p_VoucherID", requestData.VoucherID, MySqlDbType.Int64)
                .AddInput("p_VoucherCode", requestData.VoucherCode)
                .AddInput("p_VoucherName", requestData.VoucherName)
                .AddInput("p_DiscountType", requestData.DiscountType)
                .AddInput("p_DiscountValue", requestData.DiscountValue)
                .AddInput("p_MaxDiscountAmount", requestData.MaxDiscountAmount.HasValue ? (object)requestData.MaxDiscountAmount.Value : DBNull.Value)
                .AddInput("p_MinOrderAmount", requestData.MinOrderAmount.HasValue ? (object)requestData.MinOrderAmount.Value : DBNull.Value)
                .AddInput("p_StartTime", requestData.StartTime)
                .AddInput("p_EndTime", requestData.EndTime.HasValue ? (object)requestData.EndTime.Value : DBNull.Value)
                .AddInput("p_TimeSlotsJson", string.IsNullOrEmpty(requestData.TimeSlotsJson) ? DBNull.Value : requestData.TimeSlotsJson)
                .AddInput("p_DailyLimit", requestData.DailyLimit.HasValue ? (object)requestData.DailyLimit.Value : DBNull.Value)
                .AddInput("p_MaxUsage", requestData.MaxUsage.HasValue ? (object)requestData.MaxUsage.Value : DBNull.Value)
                .AddInput("p_MaxUsagePerUser", requestData.MaxUsagePerUser.HasValue ? (object)requestData.MaxUsagePerUser.Value : DBNull.Value)
                .AddInput("p_MaxUsagePerUserDaily", requestData.MaxUsagePerUserDaily.HasValue ? (object)requestData.MaxUsagePerUserDaily.Value : DBNull.Value)
                .AddInput("p_TargetAudience", string.IsNullOrEmpty(requestData.TargetAudience) ? (object)DBNull.Value : requestData.TargetAudience)
                .AddInput("p_TargetAudienceJson", string.IsNullOrEmpty(requestData.TargetAudienceJson) ? DBNull.Value : requestData.TargetAudienceJson)
                .AddInput("p_ExcludedAudienceJson", string.IsNullOrEmpty(requestData.ExcludedAudienceJson) ? DBNull.Value : requestData.ExcludedAudienceJson)
                .AddInput("p_ApplicableSchedules", string.IsNullOrEmpty(requestData.ApplicableSchedules) ? (object)DBNull.Value : requestData.ApplicableSchedules)
                .AddInput("p_IsActive", requestData.IsActive.HasValue ? (object)requestData.IsActive.Value : DBNull.Value)
                .AddInput("p_IsVisible", requestData.IsVisible.HasValue ? (object)requestData.IsVisible.Value : DBNull.Value)
                .AddInput("p_Description", string.IsNullOrEmpty(requestData.Description) ? (object)DBNull.Value : requestData.Description)
                .AddInput("p_UserAction", requestData.UserAction)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Voucher_Save", pars);
            
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            newVoucherId = pars.GetValue<long>("p_VoucherID");
            
            return response;
        }

        public BaseActionResponse ToggleVisible(VoucherToggleVisibleRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_VoucherID", requestData.VoucherID)
                .AddInput("p_IsVisible", requestData.IsVisible.HasValue ? (object)requestData.IsVisible.Value : DBNull.Value)
                .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Voucher_ToggleVisible", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public VoucherGetAudienceMembersResponse GetAudienceMembers(VoucherGetAudienceMembersRequest requestData)
        {
            var response = new VoucherGetAudienceMembersResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_VoucherID", requestData.VoucherID)
                .AddInput("p_MemberType", requestData.MemberType)
                .AddInput("p_Keyword", string.IsNullOrEmpty(requestData.Keyword) ? (object)DBNull.Value : requestData.Keyword)
                .AddInput("p_PageIndex", requestData.PageIndex)
                .AddInput("p_PageSize", requestData.PageSize)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var dataList = dbHelper.GetListSP<VoucherAudienceMemberDto>("CMS_SP_Voucher_GetAudienceMembers", pars);
            response.Members = dataList ?? new List<VoucherAudienceMemberDto>();

            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }
    }
}
