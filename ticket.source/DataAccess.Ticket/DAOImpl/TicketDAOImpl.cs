using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using Lib.Utils.Attributes;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Data;

namespace DataAccess.Ticket.DAOImpl
{
    public class TicketDAOImpl : ITicketDAO
    {
        private readonly IMySQLHelper dbHelper;
        public TicketDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            this.dbHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        }
        [LogParameter]
        public List<TicketScheduleItemPriceDto> GetItemsForSaleBySchedule(TicketGetItemsForSaleRequest request, out int responseCode, out string responseMessage)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleID", request.ScheduleId)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var list = dbHelper.GetListSP<TicketScheduleItemPriceDto>("SP_GetItemsForSaleBySchedule", pars);

            responseCode = pars.GetValue<int>("p_ResponseCode");
            responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;

            return list ?? new List<TicketScheduleItemPriceDto>();
        }
        [LogParameter]
        public TicketScheduleDetailDto GetScheduleDetailForSale(TicketGetScheduleDetailRequest request, out int responseCode, out string responseMessage)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", request.ScheduleId)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            var result = dbHelper.GetInstanceSP<TicketScheduleDetailDto>("SP_GetScheduleDetailForSale", pars);

            responseCode = pars.GetValue<int>("p_ResponseCode");
            responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;

            return result;
        }
        [LogParameter]
        public List<TicketShowSeatMapItemDto> GetShowSeatMap(TicketGetShowSeatMapRequest request, out int responseCode, out string responseMessage, out string backgroundImageUrl)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_IsJson", 0)
                .AddInput("p_ScheduleId", request.ScheduleId)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .AddOutput("p_BackgroundImageUrl", MySqlDbType.VarChar, 2048)
                .Build();

            var list = dbHelper.GetListSP<TicketShowSeatMapItemDto>("SP_GetShowSeatMap_JSON", pars);

            responseCode = pars.GetValue<int>("p_ResponseCode");
            responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            backgroundImageUrl = pars.GetValue<string>("p_BackgroundImageUrl") ?? string.Empty;

            return list ?? new List<TicketShowSeatMapItemDto>();
        }
        [LogParameter]
        public TicketShowSchedulesDto GetShowSchedules(TicketGetShowSchedulesRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", request.ShowID)

                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var result = dbHelper.GetInstanceSP<TicketShowSchedulesDto>("SP_B2C_GetShowSchedules", pars);

            var code = pars.GetValue<int>("p_ResponseCode");
            var msg = pars.GetValue<string>("p_ResponseMessage");

            if (result == null)
            {
                result = new TicketShowSchedulesDto();
            }

            result.ResponseCode = code;
            result.ResponseMessage = msg ?? "";

            return result;
        }
        [LogParameter]
        public TicketGetCheckoutSeatPricesResponse GetCheckoutSeatPrices(TicketGetCheckoutSeatPricesRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", request.ScheduleId)
                .AddInput("p_SeatIdJson", string.IsNullOrEmpty(request.SeatIdJson) ? DBNull.Value : request.SeatIdJson)
                .AddInput("p_PartnerId", request.PartnerId ?? (object)DBNull.Value)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .AddOutput("p_AppliedRuleId", MySqlDbType.Int32)
                .AddOutput("p_SubtotalAmount", MySqlDbType.Int64)
                .AddOutput("p_DiscountAmount", MySqlDbType.Int64)
                .AddOutput("p_TotalAmount", MySqlDbType.Int64)
                .AddOutput("p_SeatCount", MySqlDbType.Int32)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_GetCheckoutSeatPrices", pars);

            return new TicketGetCheckoutSeatPricesResponse
            {
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "",
                AppliedRuleId = pars.GetValue<int?>("p_AppliedRuleId"),
                SubtotalAmount = pars.GetValue<long?>("p_SubtotalAmount"),
                DiscountAmount = pars.GetValue<long?>("p_DiscountAmount"),
                TotalAmount = pars.GetValue<long?>("p_TotalAmount"),
                SeatCount = pars.GetValue<int?>("p_SeatCount")
            };
        }
        [LogParameter]
        public TicketOrderCreateAndCheckoutResponse CreateAndCheckoutOrder(TicketOrderCreateAndCheckoutRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", request.ScheduleId)
                .AddInput("p_CustomerID", request.CustomerID ?? (object)DBNull.Value)
                .AddInput("p_PartnerId", request.PartnerId ?? (object)DBNull.Value)
                .AddInput("p_SeatJson", string.IsNullOrEmpty(request.SeatJson) ? DBNull.Value : request.SeatJson)
                .AddInput("p_ItemJson", string.IsNullOrEmpty(request.ItemJson) ? DBNull.Value : request.ItemJson)
                .AddInput("p_BookingType", string.IsNullOrEmpty(request.BookingType) ? DBNull.Value : request.BookingType)
                .AddInput("p_PaymentMethod", string.IsNullOrEmpty(request.PaymentMethod) ? DBNull.Value : request.PaymentMethod)
                .AddInput("p_VoucherCode", string.IsNullOrEmpty(request.VoucherCode) ? DBNull.Value : request.VoucherCode)
                .AddInput("p_IsB2BHold", request.IsB2BHold ?? (object)DBNull.Value)
                .AddInput("p_PartnerNote", string.IsNullOrEmpty(request.PartnerNote) ? DBNull.Value : request.PartnerNote)
                .AddInput("p_TotalAmount", request.TotalAmount)
                .AddInput("p_BuyerName", string.IsNullOrEmpty(request.BuyerName) ? DBNull.Value : request.BuyerName)
                .AddInput("p_BuyerPhone", string.IsNullOrEmpty(request.BuyerPhone) ? DBNull.Value : request.BuyerPhone)
                .AddInput("p_BuyerEmail", string.IsNullOrEmpty(request.BuyerEmail) ? DBNull.Value : request.BuyerEmail)
                .AddInput("p_AffiliateCode", string.IsNullOrEmpty(request.AffiliateCode) ? DBNull.Value : request.AffiliateCode)
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 1000)
                .AddOutput("p_OutOrderID", MySqlDbType.Int64)
                .AddOutput("p_OutPaymentCode", MySqlDbType.VarChar, 50)
                .AddOutput("p_OutOrderToken", MySqlDbType.Guid)
                .AddOutput("p_OutTotalAmount", MySqlDbType.Int64)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_Order_CreateAndCheckout", pars);

            return new TicketOrderCreateAndCheckoutResponse
            {
                ResponseCode = (int)pars.GetValue<long>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "",
                OutOrderID = pars.GetValue<long?>("p_OutOrderID"),
                OutTotalAmount = pars.GetValue<long?>("p_OutTotalAmount"),
                OutPaymentCode = pars.GetValue<string>("p_OutPaymentCode") ?? "",
                OutOrderToken = pars.GetValue<Guid?>("p_OutOrderToken")
            };
        }
        [LogParameter]
        public BaseActionResponse ConfirmOrder(TicketOrderConfirmRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_OrderID", request.OrderID)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_Order_Confirm", pars);

            return new BaseActionResponse
            {
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
            };
        }
        [LogParameter(WriteLogFull = true)]
        public TicketOrderGetByIdResponse GetOrderById(TicketOrderGetByIdRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_OrderID", request.OrderID ?? (object)DBNull.Value)
                .AddInput("p_PaymentCode", string.IsNullOrEmpty(request.PaymentCode) ? DBNull.Value : request.PaymentCode)
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var result = dbHelper.GetInstanceSP<TicketOrderGetByIdResponse>("SP_Order_GetById", pars);

            var code = pars.GetValue<long>("p_ResponseCode");
            var msg = pars.GetValue<string>("p_ResponseMessage");

            if (result == null)
            {
                result = new TicketOrderGetByIdResponse();
            }

            result.ResponseCode = (int)code;
            result.ResponseMessage = msg ?? "";

            return result;
        }
        [LogParameter(WriteLogFull = true)]
        public TicketOrderGetByTokenResponse GetOrderByToken(Guid orderToken)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_OrderToken", orderToken)
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var result = dbHelper.GetInstanceSP<TicketOrderGetByTokenResponse>("SP_Order_GetByToken", pars);

            var code = pars.GetValue<long>("p_ResponseCode");
            var msg = pars.GetValue<string>("p_ResponseMessage");

            if (result == null)
            {
                result = new TicketOrderGetByTokenResponse();
            }

            result.ResponseCode = (int)code;
            result.ResponseMessage = msg ?? "";

            return result;
        }
        [LogParameter]
        public BaseActionResponse AddOrderFnB(TicketOrderAddFnBRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_OrderID", request.OrderID)
                .AddInput("p_ItemsJson", string.IsNullOrEmpty(request.ItemsJson) ? DBNull.Value : request.ItemsJson)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_Order_AddFnB", pars);

            return new BaseActionResponse
            {
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
            };
        }
        [LogParameter]
        public BaseActionResponse UpdateOrderPayment(TicketOrderPaymentUpdateRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_PaymentCode", request.PaymentCode)
                .AddInput("p_TransCode_Gateway", string.IsNullOrEmpty(request.TransCodeGateway) ? DBNull.Value : request.TransCodeGateway)
                .AddInput("p_Amount", request.Amount)
                .AddInput("p_GatewayStatus", string.IsNullOrEmpty(request.GatewayStatus) ? DBNull.Value : request.GatewayStatus)
                .AddInput("p_Reason", request.Reason)
                .AddInput("p_ResponsePayload", string.IsNullOrEmpty(request.ResponsePayload) ? DBNull.Value : request.ResponsePayload)
                .AddInput("p_PaymentMethod", string.IsNullOrEmpty(request.PaymentMethod) ? DBNull.Value : request.PaymentMethod)
                .AddOutput("p_ResponseCode", MySqlDbType.Int64) // ResponseCode = 3: Đơn đã hủy, tiến hành hoàn tiền
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_OrderPayment_Update", pars);

            return new BaseActionResponse
            {
                ResponseCode = (int)pars.GetValue<long>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
            };
        }
        [LogParameter]
        public BaseActionResponse TrackAffiliateClick(TicketAffiliateTrackClickRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_AffiliateCode", request.AffiliateCode)
                .AddInput("p_ShowID", request.ShowID ?? (object)DBNull.Value)
                .AddInput("p_IPAddress", string.IsNullOrEmpty(request.IPAddress) ? DBNull.Value : request.IPAddress)
                .AddInput("p_UserAgent", string.IsNullOrEmpty(request.UserAgent) ? DBNull.Value : request.UserAgent)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 1000)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_Affiliate_TrackClick", pars);

            return new BaseActionResponse
            {
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
            };
        }

        [LogParameter]
        public TicketAffiliateGenerateShortLinkResponse GenerateAffiliateShortLink(TicketAffiliateGenerateShortLinkRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_TargetUrl", request.TargetUrl)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .AddOutput("p_ShortCode", MySqlDbType.VarChar, 10)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_Affiliate_GenerateShortLink", pars);

            var responseCode = pars.GetValue<int>("p_ResponseCode");
            var responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            var shortCode = pars.GetValue<string>("p_ShortCode") ?? "";
            return new TicketAffiliateGenerateShortLinkResponse
            {
                ResponseCode = responseCode,
                ResponseMessage = responseMessage,
                ShortCode = shortCode
            };
        }

        [LogParameter]
        public TicketAffiliateResolveShortLinkResponse ResolveAffiliateShortLink(TicketAffiliateResolveShortLinkRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShortCode", request.ShortCode)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .AddOutput("p_TargetUrl", MySqlDbType.VarChar, 1000)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_Affiliate_ResolveShortLink", pars);

            return new TicketAffiliateResolveShortLinkResponse
            {
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "",
                TargetUrl = pars.GetValue<string>("p_TargetUrl") ?? ""
            };
        }

        [LogParameter]
        public TicketCalculateVoucherResponse CalculateVoucher(TicketCalculateVoucherRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_VoucherCode", request.VoucherCode)
                .AddInput("p_Subtotal", request.Subtotal)
                .AddInput("p_CustomerID", request.CustomerID ?? (object)DBNull.Value)

                .AddOutput("p_VoucherID", MySqlDbType.Int64)
                .AddOutput("p_DiscountAmount", MySqlDbType.Int64)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_B2C_CalculateVoucher", pars);

            return new TicketCalculateVoucherResponse
            {
                VoucherID = pars.GetValue<long?>("p_VoucherID"),
                DiscountAmount = pars.GetValue<long>("p_DiscountAmount"),
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
            };
        }
        [LogParameter]
        public BaseActionResponse RequestRefund(TicketRequestRefundRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_OrderID", request.OrderID)
                .AddInput("p_CustomerID", request.CustomerID)
                .AddInput("p_Reason", string.IsNullOrEmpty(request.Reason) ? DBNull.Value : request.Reason)

                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_B2C_RequestRefund", pars);

            return new BaseActionResponse
            {
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
            };
        }
    }
}
