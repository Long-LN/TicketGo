using APIClient.LibraryAPIs.IAPIClient;
using APIClient.LibraryAPIs.Models;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Model.Admin;
using Service.Admin.Helper;
using Service.Admin.IService;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Configuration;

namespace Service.Admin.Service
{
    public class TicketService : ITicketService
    {
        private static bool IsLocal => Config.configuration.GetValue<bool>("Ticket:Local:Enabled");
        private const string CustomerContactType = "CUSTOMER";
        private const string DefaultCancelReason = "Hủy vé từ CMS";
        private const string DefaultActionBy = "cms";
        private readonly ITicketDAO ticketDAO;
        private readonly IContactDAO contactDAO;
        private readonly IOrderDAO orderDAO;
        private readonly ITicketCancelEmailService ticketCancelEmailService;

        private const string RefundStateCompleted = "COMPLETED";
        private const string RefundStatePending = "PENDING";
        private const string RefundStateFailed = "FAILED";
        private const string EmailStateSent = "SENT";
        private const string EmailStateFailed = "FAILED";
        private const string EmailStateNotSent = "NOT_SENT";
        private const string CancelTicketEmailTemplateName = "cancel-ticket-ticket";
        private const string PendingRefundEmailTemplateName = "pending-refund-ticket";
        private const string CancelSpFailedMessage = "Không thể hủy vé";
        private const string RefundSpFailedMessage = "Không thể hoàn tiền";
        private const string RefundGatewayCallFailedMessage = "Có lỗi khi gọi sang cổng thanh toán";

        public TicketService(
            ITicketDAO ticketDAO,
            IContactDAO contactDAO,
            IOrderDAO orderDAO,
            ITicketCancelEmailService ticketCancelEmailService)
        {
            this.ticketDAO = ticketDAO;
            this.contactDAO = contactDAO;
            this.orderDAO = orderDAO;
            this.ticketCancelEmailService = ticketCancelEmailService;
        }

        public Task<DataResponsive> RevokeTicketLocal(TicketRevokeLocal_RequestData requestData)
        {
            var response = new DataResponsive();
            if (!IsLocal)
            {
                return Task.FromResult(response.returnData(EResponseCode.FAIL, "Thao tác chỉ hỗ trợ môi trường local."));
            }
            if (requestData.TicketId <= 0)
            {
                return Task.FromResult(response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vé không hợp lệ."));
            }
            if (string.IsNullOrWhiteSpace(requestData.Reason) || requestData.Reason.Length > 255)
            {
                return Task.FromResult(response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Cần nhập lý do không quá 255 ký tự."));
            }
            try
            {
                var result = ticketDAO.RevokeTicket(new RevokeTicketRequest
                {
                    TicketId = requestData.TicketId,
                    Reason = requestData.Reason.Trim(),
                    ActionType = "REVOKE",
                    CreatedBy = requestData.ActionBy,
                    Source = "CMS"
                });
                response.returnData(result.ResponseCode, result.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.LogInfo($"Local operational revocation failed: TicketId={requestData.TicketId}, ExceptionType={ex.GetType().Name}");
                response.returnData(EResponseCode.EXCEPTION);
            }
            return Task.FromResult(response);
        }

        public Task<DataResponsive<TicketShowDropdown_ResponseData>> GetTicketShowDropdown(TicketShowDropdown_RequestData requestData)
        {
            var responseData = new DataResponsive<TicketShowDropdown_ResponseData>();
            var returnData = new TicketShowDropdown_ResponseData();
            if (!IsLocal)
            {
                NLogLogger.LogInfo($"requestData: {requestData}");
            }

            try
            {
                var daoRes = ticketDAO.GetTicketShowDropdown(new GetTicketShowDropdownRequest
                {
                    Keyword = requestData.Keyword
                });

                returnData.Shows = MapShowDropdownItems(daoRes.Shows);
                responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            if (!IsLocal)
            {
                NLogLogger.LogInfo($"responseData: {responseData}");
            }
            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<TicketScheduleDropdown_ResponseData>> GetTicketScheduleDropdown(TicketScheduleDropdown_RequestData requestData)
        {
            var responseData = new DataResponsive<TicketScheduleDropdown_ResponseData>();
            var returnData = new TicketScheduleDropdown_ResponseData();
            if (!IsLocal)
            {
                NLogLogger.LogInfo($"requestData: {requestData}");
            }

            try
            {
                var daoRes = ticketDAO.GetTicketScheduleDropdown(new GetTicketScheduleDropdownRequest
                {
                    ShowId = requestData.ShowId,
                    FromDate = requestData.FromDate,
                    ToDate = requestData.ToDate
                });

                returnData.Schedules = MapScheduleDropdownItems(daoRes.Schedules);
                responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            if (!IsLocal)
            {
                NLogLogger.LogInfo($"responseData: {responseData}");
            }
            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<TicketStatusOptions_ResponseData>> GetTicketStatusOptions(TicketStatusOptions_RequestData requestData)
        {
            var responseData = new DataResponsive<TicketStatusOptions_ResponseData>();
            var returnData = new TicketStatusOptions_ResponseData();
            if (!IsLocal)
            {
                NLogLogger.LogInfo($"requestData: {requestData}");
            }

            try
            {
                returnData.OrderStatuses = TicketStatusConverter.GetOrderStatusOptions();
                returnData.TransactionStatuses = TicketStatusConverter.GetTransactionStatusOptions();
                responseData.returnData(returnData, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            if (!IsLocal)
            {
                NLogLogger.LogInfo($"responseData: {responseData}");
            }
            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<TicketGetList_ResponseData>> GetTicketList(TicketGetList_RequestData requestData)
        {
            var responseData = new DataResponsive<TicketGetList_ResponseData>();
            var returnData = new TicketGetList_ResponseData();
            if (!IsLocal)
            {
                NLogLogger.LogInfo($"requestData: {requestData}");
            }

            try
            {
                var daoRes = ticketDAO.GetTicketList(new GetTicketListRequest
                {
                    Keyword = requestData.Keyword,
                    FromDate = requestData.FromDate,
                    ToDate = requestData.ToDate,
                    ShowId = requestData.ShowId,
                    ScheduleId = requestData.ScheduleId,
                    CustomerType = requestData.CustomerType,
                    OrderStatus = requestData.OrderStatus,
                    TransactionStatus = requestData.TransactionStatus,
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                });

                returnData.TotalRecords = daoRes.TotalRecords;
                returnData.Tickets = MapTicketListItems(daoRes.Tickets);
                responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            if (!IsLocal)
            {
                NLogLogger.LogInfo($"responseData: {responseData.Data.TotalRecords}");
            }
            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<TicketGetDetail_ResponseData>> GetTicketDetail(TicketGetDetail_RequestData requestData)
        {
            var responseData = new DataResponsive<TicketGetDetail_ResponseData>();
            var returnData = new TicketGetDetail_ResponseData();
            if (!IsLocal)
            {
                NLogLogger.LogInfo($"requestData: {requestData}");
            }

            try
            {
                var daoRes = ticketDAO.GetTicketDetail(new GetTicketDetailRequest
                {
                    OrderId = requestData.OrderId
                });

                var mappedTicketInfo = MapTicketDetail(daoRes.TicketInfo);
                LogTicketDetailMapping(daoRes.TicketInfo, mappedTicketInfo);
                returnData.TicketInfo = mappedTicketInfo;
                returnData.SeatHistories = MapSeatHistories(daoRes.SeatHistories);
                responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            if (!IsLocal)
            {
                NLogLogger.LogInfo($"responseData: {responseData}");
            }
            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<TicketCancel_ResponseData>> CancelTicket(TicketCancel_RequestData requestData)
        {
            return Task.FromResult(new DataResponsive<TicketCancel_ResponseData>().returnData(EResponseCode.FAIL, "D?ng ??n web local ?? x? l? y?u c?u h?y v? ghi nh?n ho?n ti?n."));
        }

        private void RefreshCancelResponseFromLatestDetail(TicketCancel_ResponseData target, long orderId)
        {
            try
            {
                var refreshedDetail = ticketDAO.GetTicketDetail(new GetTicketDetailRequest
                {
                    OrderId = orderId
                });

                if (refreshedDetail.ResponseCode > 0 && refreshedDetail.TicketInfo != null)
                {
                    PopulateCancelResponse(target, refreshedDetail.TicketInfo.OrderStatus, refreshedDetail.TicketInfo.Reason);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
        }

        private static void PopulateCancelResponse(TicketCancel_ResponseData target, string? orderStatus, string? reason)
        {
            target.OrderStatus = TicketStatusConverter.MapOrderStatus(orderStatus);
            target.Reason = reason ?? string.Empty;
        }

        private static void PopulateCancelResponse(TicketCancel_ResponseData target, TicketDetailRawData? detail, string? requestReason)
        {
            target.OrderStatus = TicketStatusConverter.MapOrderStatus(detail?.OrderStatus);
            target.TransactionStatus = TicketStatusConverter.MapTransactionStatus(detail?.TransactionStatus);
            target.Reason = !string.IsNullOrWhiteSpace(detail?.Reason)
                ? detail.Reason
                : (requestReason ?? string.Empty);
        }


        private static void LogTicketDetailMapping(TicketDetailRawData? raw, TicketDetailModel? mapped)
        {
            NLogLogger.LogInfo(
                $"GetTicketDetail mapping: orderId = {raw?.OrderID ?? mapped?.OrderId ?? 0}, " +
                $"paymentCode = {raw?.PaymentCode?.Trim() ?? mapped?.OrderCode?.Trim()}, " +
                $"rawAffiliateCodePresent = {HasAffiliateCode(raw?.AffiliateCode)}, " +
                $"mappedTicketInfoAffiliateCodePresent = {HasAffiliateCode(mapped?.AffiliateCode)}.");
        }


        private static void LogRefundGatewayDecision(
            string flowName,
            long orderId,
            TicketDetailRawData? detail,
            string paymentMethod,
            bool shouldCallRefundGateway,
            string skipReason)
        {
            var transactionStatusPresent = !string.IsNullOrWhiteSpace(detail?.TransactionStatus);
            var normalizedOrderStatus = NormalizeCode(detail?.OrderStatus);
            var normalizedPaymentMethod = NormalizeCode(paymentMethod);
            var refundAsyncAction = shouldCallRefundGateway ? "call" : "skip";
            var skipReasonText = shouldCallRefundGateway ? string.Empty : $" skipReason = {skipReason}.";

            NLogLogger.LogInfo(
                $"{flowName} refund gateway decision: orderId = {orderId}, paymentCode = {detail?.PaymentCode?.Trim()}, " +
                $"paymentMethod = {normalizedPaymentMethod}, orderStatus = {normalizedOrderStatus}, " +
                $"transactionStatusPresent = {transactionStatusPresent}, shouldCallRefundGateway = {shouldCallRefundGateway}, " +
                $"refundAsyncAction = {refundAsyncAction}." +
                skipReasonText);
        }

        private static void LogTicketEmailSendStart(
            string flowName,
            string actionType,
            TicketDetailRawData? detail,
            bool afterGatewayRefund,
            bool refundGatewaySkipped)
        {
            var recipientEmailPresent = !string.IsNullOrWhiteSpace(detail?.CustomerEmail);
            var recipientCount = recipientEmailPresent ? 1 : 0;

            NLogLogger.LogInfo(
                $"{flowName} email send start: orderId = {detail?.OrderID ?? 0}, paymentCode = {detail?.PaymentCode?.Trim()}, " +
                $"actionType = {actionType}, recipientEmailPresent = {recipientEmailPresent}, recipientCount = {recipientCount}, " +
                $"afterGatewayRefund = {afterGatewayRefund}, refundGatewaySkipped = {refundGatewaySkipped}.");
        }

        private static void LogTicketEmailSendResult(
            string flowName,
            string actionType,
            long orderId,
            TicketDetailRawData? detail,
            TicketCancelEmailResult emailResult)
        {
            var message = emailResult?.Message ?? string.Empty;
            var state = emailResult?.State ?? string.Empty;
            var success = emailResult?.Success ?? false;
            var logMessage =
                $"{flowName} email send result: orderId = {orderId}, paymentCode = {detail?.PaymentCode?.Trim()}, " +
                $"actionType = {actionType}, success = {success}, state = {state}, message = {message}.";

            if (success)
            {
                NLogLogger.LogInfo(logMessage);
            }
            else
            {
                NLogLogger.LogWarning(logMessage);
            }
        }

        private static bool HasAffiliateCode(string? affiliateCode)
        {
            return !string.IsNullOrWhiteSpace(affiliateCode);
        }

        private static void PopulateRefundResponse(TicketRefundFailed_ResponseData target, TicketDetailRawData? detail, string? requestReason)
        {
            target.OrderStatus = TicketStatusConverter.MapOrderStatus(detail?.OrderStatus);
            target.TransactionStatus = TicketStatusConverter.MapTransactionStatus(detail?.TransactionStatus);
            target.Reason = !string.IsNullOrWhiteSpace(detail?.Reason)
                ? detail.Reason
                : (requestReason ?? string.Empty);
        }

        private static long ResolveRefundAmount(TicketDetailRawData detail)
        {
            var gatewayAmount = ConvertAmountToLong(detail.GatewayAmount);
            if (gatewayAmount > 0)
            {
                return gatewayAmount;
            }

            var totalAmount = ConvertAmountToLong(detail.TotalAmount);
            if (totalAmount > 0)
            {
                return totalAmount;
            }

            return ConvertAmountToLong(detail.SubtotalAmount);
        }

        private static long ConvertAmountToLong(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return 0L;
            }

            return Convert.ToInt64(Math.Abs(Convert.ToDecimal(value)));
        }

        private static string BuildFailedGatewayMessage(int gatewayCode, string? gatewayMessage)
        {
            if (!string.IsNullOrWhiteSpace(gatewayMessage))
            {
                return gatewayMessage;
            }

            return gatewayCode switch
            {
                -1 => "Gửi yêu cầu hoàn tiền không thành công.",
                -3 => "Đơn hàng này đã được hoàn tiền trước đó.",
                -50 => "Tài khoản nhận hoàn không tồn tại.",
                -99 => "Hệ thống cổng hoàn tiền đang bận. Vui lòng thử lại sau.",
                -101 => "Gửi yêu cầu hoàn tiền không thành công.",
                -102 => "Gửi yêu cầu hoàn tiền không thành công.",
                -103 => "Số tiền hoàn vượt quá giá trị đơn hàng.",
                -104 => "Gửi yêu cầu hoàn tiền không thành công.",
                -600 => "Thông tin tích hợp không đúng.",
                -601 => "Thông tin tích hợp không đúng.",
                -602 => "Thông tin tích hợp không đúng.",
                -603 => "Danh sách mã đơn hàng merchant rỗng.",
                -604 => "App không tồn tại với tài khoản.",
                -605 => "Website không tồn tại với tài khoản.",
                -700 => "Thông tin hoàn tiền không hợp lệ.",
                -701 => "Đơn hàng không tồn tại.",
                -703 => "Đơn hàng không tồn tại.",
                -704 => "Số tiền hoàn không hợp lệ.",
                -705 => "Không tìm thấy đơn hàng trên cổng thanh toán.",
                -1001 => "Gửi yêu cầu hoàn tiền không thành công.",
                -1002 => "Chữ ký hoàn tiền không hợp lệ.",
                _ => "Không thể hoàn tiền qua cổng thanh toán."
            };
        }

        private static void LogOriginalResponseBeforeOverride(
            string flow,
            long orderId,
            string source,
            int responseCode,
            string? responseMessage)
        {
            NLogLogger.LogWarning(
                $"{flow} old {source} response before override for orderId = {orderId}. " +
                $"responseCode = {responseCode}. message = {responseMessage}.");
        }

        private TicketCancelEmailMessage CreateTicketCancelEmailMessage(
            TicketDetailRawData? detail,
            IEnumerable<TicketSeatHistoryRawItem>? seatHistories,
            long refundAmount,
            string contactInfo)
        {
            return CreateTicketEmailMessage(
                CancelTicketEmailTemplateName,
                detail,
                seatHistories,
                refundAmount,
                contactInfo);
        }

        private TicketCancelEmailMessage CreatePendingRefundEmailMessage(
            TicketDetailRawData? detail,
            IEnumerable<TicketSeatHistoryRawItem>? seatHistories,
            long refundAmount,
            string contactInfo)
        {
            return CreateTicketEmailMessage(
                PendingRefundEmailTemplateName,
                detail,
                seatHistories,
                refundAmount,
                contactInfo,
                detail?.TransCode_Gateway);
        }

        private TicketCancelEmailMessage CreateTicketEmailMessage(
            string templateName,
            TicketDetailRawData? detail,
            IEnumerable<TicketSeatHistoryRawItem>? seatHistories,
            long refundAmount,
            string contactInfo,
            string? transactionCode = null)
        {
            return new TicketCancelEmailMessage
            {
                TemplateName = templateName,
                ToEmail = !string.IsNullOrWhiteSpace(detail?.BuyerEmail)
                            ? detail.BuyerEmail.Trim()
                            : detail?.CustomerEmail?.Trim() ?? string.Empty,
                TransactionCode = transactionCode ?? string.Empty,
                CustomerName = ResolveCustomerName(detail?.CustomerName, detail?.BuyerName),
                ShowName = detail?.ShowName ?? string.Empty,
                ShowTime = detail?.ShowSchedule ?? string.Empty,
                TicketCode = detail?.PaymentCode ?? string.Empty,
                BookingTime = detail?.CreatedAt,
                SeatList = BuildSeatList(seatHistories),
                SeatCount = ResolveSeatCount(detail, seatHistories),
                TotalRefundAmount = refundAmount,
                ContactInfo = contactInfo
            };
        }

        private string TryLoadCustomerContactInfo()
        {
            try
            {
                var contactResponse = contactDAO.GetAllContact(new GetAllContactRequest());
                var customerContact = (contactResponse?.Contacts ?? Enumerable.Empty<ContactDto>())
                    .FirstOrDefault(x => string.Equals(x.ContactType?.Trim(), CustomerContactType, StringComparison.OrdinalIgnoreCase));

                return BuildCustomerContactInfo(customerContact);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return "Vui lòng liên hệ Liên đoàn Xiếc Việt Nam để được hỗ trợ.";
            }
        }

        private static string BuildCustomerContactInfo(ContactDto? contact)
        {
            if (contact == null)
            {
                return "Vui lòng liên hệ Liên đoàn Xiếc Việt Nam để được hỗ trợ.";
            }

            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(contact.Phone))
            {
                parts.Add($"Điện thoại: {contact.Phone.Trim()}");
            }

            if (!string.IsNullOrWhiteSpace(contact.Email))
            {
                parts.Add($"Email: {contact.Email.Trim()}");
            }

            //if (!string.IsNullOrWhiteSpace(contact.Address))
            //{
            //    parts.Add($"Địa chỉ: {contact.Address.Trim()}");
            //}

            return parts.Count > 0
                ? string.Join(Environment.NewLine, parts)
                : "Vui lòng liên hệ Liên đoàn Xiếc Việt Nam để được hỗ trợ.";
        }

        private static string BuildSeatList(IEnumerable<TicketSeatHistoryRawItem>? seatHistories)
        {
            var seatList = (seatHistories ?? Enumerable.Empty<TicketSeatHistoryRawItem>())
                .Select(x => x.SeatPosition?.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return seatList.Count > 0 ? string.Join(", ", seatList) : "Không xác định";
        }

        private static int ResolveSeatCount(TicketDetailRawData? detail, IEnumerable<TicketSeatHistoryRawItem>? seatHistories)
        {
            if ((detail?.TotalSeat ?? 0) > 0)
            {
                return detail.TotalSeat;
            }

            return (seatHistories ?? Enumerable.Empty<TicketSeatHistoryRawItem>())
                .Select(x => x.TicketID)
                .Distinct()
                .Count(x => x > 0);
        }

        public Task<DataResponsive<TicketRefundFailed_ResponseData>> RefundFailedTicket(TicketRefundFailed_RequestData requestData)
        {
            return Task.FromResult(new DataResponsive<TicketRefundFailed_ResponseData>().returnData(EResponseCode.FAIL, "D?ng ??n web local ?? x? l? y?u c?u h?y v? ghi nh?n ho?n ti?n."));
        }

        private static List<TicketShowDropdownItemModel> MapShowDropdownItems(IEnumerable<TicketShowDropdownRawItem> items)
        {
            return (items ?? Enumerable.Empty<TicketShowDropdownRawItem>())
                .Select(x => new TicketShowDropdownItemModel
                {
                    ShowId = x.ShowID,
                    ShowCode = x.ShowCode ?? string.Empty,
                    ShowName = x.ShowName ?? string.Empty,
                    Status = x.Status ?? string.Empty
                })
                .ToList();
        }

        private static List<TicketScheduleDropdownItemModel> MapScheduleDropdownItems(IEnumerable<TicketScheduleDropdownRawItem> items)
        {
            return (items ?? Enumerable.Empty<TicketScheduleDropdownRawItem>())
                .Select(x => new TicketScheduleDropdownItemModel
                {
                    ScheduleId = x.ScheduleId,
                    ShowId = x.ShowID,
                    ShowName = x.ShowName ?? string.Empty,
                    StartTime = x.StartTime,
                    EndTime = x.EndTime,
                    Status = x.Status ?? string.Empty
                })
                .ToList();
        }

        private static List<TicketListItemModel> MapTicketListItems(IEnumerable<TicketListRawItem> items)
        {
            return (items ?? Enumerable.Empty<TicketListRawItem>())
                .Select(MapTicketListItem)
                .ToList();
        }

        private static TicketListItemModel MapTicketListItem(TicketListRawItem row)
        {
            var subtotalAmount = ConvertAmountValue(row.SubtotalAmount);
            var discountAmount = ConvertAmountValue(row.DiscountAmount);
            var commissionAmount = ConvertAmountValue(row.CommissionAmount);
            var totalAmount = ConvertAmountValue(row.TotalAmount);
            var paymentFee = ConvertAmountValue(row.FeeAmount);
            if (paymentFee < 0)
            {
                paymentFee = 0;
            }

            var paymentMethod = ResolvePaymentMethod(row.GatewayPaymentMethod, row.PaymentMethod);

            return new TicketListItemModel
            {
                OrderId = row.OrderID,
                ShowId = row.ShowID,
                ScheduleId = row.ScheduleId,
                CreatedAt = row.CreatedAt,
                FinishedAt = row.UpdatedAt ?? row.TransactionUpdatedAt,
                OrderCode = row.PaymentCode ?? string.Empty,
                TransactionCode = row.TransCode_Gateway ?? string.Empty,
                PartnerCode = row.PartnerCode ?? string.Empty,
                ShowName = row.ShowName ?? string.Empty,
                ScheduleText = FormatDateTime(row.StartTime),
                CustomerType = row.CustomerType ?? string.Empty,
                CustomerName = ResolveCustomerName(row.CustomerName, row.PartnerName),
                CustomerEmail = row.CustomerEmail ?? string.Empty,
                CustomerPhone = row.CustomerPhone ?? string.Empty,
                AffiliateCode = row.AffiliateCode,
                SeatNames = row.SeatNames ?? string.Empty,
                SeatCount = row.SeatCount,
                SubtotalAmount = subtotalAmount,
                DiscountAmount = discountAmount,
                CommissionAmount = commissionAmount,
                TotalAmount = totalAmount,
                OrderAmount = subtotalAmount,
                PaymentFee = paymentFee,
                FinalAmount = totalAmount,
                PaymentMethod = paymentMethod,
                Description = row.GatewayDescription ?? string.Empty,
                OrderStatus = TicketStatusConverter.MapOrderStatus(row.OrderStatus),
                TransactionStatus = TicketStatusConverter.MapTransactionStatus(row.TransactionStatus),
                Reason = row.Reason ?? string.Empty,
                CanCancel = !IsLocal && CanCancelOrder(row.OrderStatus, row.TransactionStatus, paymentMethod),
                CanRefund = !IsLocal && CanRefundOrder(row.OrderStatus, row.TransactionStatus)
            };
        }

        private static TicketDetailModel MapTicketDetail(TicketDetailRawData raw)
        {
            if (raw == null)
            {
                return null;
            }

            var totalAmount = ConvertAmountValue(raw.TotalAmount);
            var subtotalAmount = ConvertAmountValue(raw.SubtotalAmount);
            var paymentFee = ConvertAmountValue(raw.FeeAmount);
            if (paymentFee < 0)
            {
                paymentFee = 0;
            }

            return new TicketDetailModel
            {
                OrderId = raw.OrderID,
                ShowId = raw.ShowID,
                ScheduleId = raw.ScheduleId,
                CreatedAt = raw.CreatedAt,
                FinishedAt = raw.FinishedAt,
                OrderCode = raw.PaymentCode ?? string.Empty,
                TransactionCode = raw.TransCode_Gateway ?? string.Empty,
                PartnerCode = raw.PartnerCode ?? string.Empty,
                PartnerName = raw.PartnerName ?? string.Empty,
                ShowName = raw.ShowName ?? string.Empty,
                ScheduleText = raw.ShowSchedule ?? string.Empty,
                CustomerName = ResolveCustomerName(raw.CustomerName, raw.PartnerName),
                CustomerEmail = raw.CustomerEmail ?? string.Empty,
                CustomerPhone = raw.CustomerPhone ?? string.Empty,
                AffiliateCode = raw.AffiliateCode,
                SeatCount = raw.TotalSeat,
                SubtotalAmount = subtotalAmount,
                TotalAmount = totalAmount,
                OrderAmount = subtotalAmount,
                PaymentFee = paymentFee,
                FinalAmount = totalAmount,
                PaymentMethod = ResolvePaymentMethod(raw.GatewayPaymentMethod, raw.PaymentMethod),
                Description = raw.GatewayDescription ?? string.Empty,
                Reason = raw.Reason ?? string.Empty,
                OrderStatus = TicketStatusConverter.MapOrderStatus(raw.OrderStatus),
                TransactionStatus = TicketStatusConverter.MapTransactionStatus(raw.TransactionStatus)
            };
        }

        private static List<TicketSeatHistoryModel> MapSeatHistories(IEnumerable<TicketSeatHistoryRawItem> items)
        {
            return (items ?? Enumerable.Empty<TicketSeatHistoryRawItem>())
                .Select(x => new TicketSeatHistoryModel
                {
                    Stt = Convert.ToInt32(x.STT),
                    TicketId = x.TicketID,
                    TicketCode = x.TicketCode ?? string.Empty,
                    QRCodeHash = x.QRCodeHash,
                    TicketStatus = x.TicketStatus,
                    CanRevoke = IsLocal && x.CanRevoke,
                    SeatType = x.SeatType ?? string.Empty,
                    SeatPosition = x.SeatPosition ?? string.Empty,
                    Amount = ConvertAmountValue(x.UnitPrice),
                    CheckInStatus = Convert.ToInt32(x.CheckInStatus),
                    CheckInStatusText = x.CheckInStatusLabel ?? string.Empty,
                    CheckInTime = x.CheckInTime,
                    CheckInStaff = x.CheckInBy ?? string.Empty,
                    LastAction = x.LastAction ?? string.Empty,
                    LastActionAt = x.LastActionAt,
                    LastActionBy = x.LastActionBy ?? string.Empty
                })
                .ToList();
        }

        private static bool CanCancelOrder(string? orderStatus, string? transactionStatus, string? paymentMethod)
        {
            if (!IsSuccessfulOrderStatus(orderStatus))
            {
                return false;
            }

            return IsSuccessfulTransactionStatus(transactionStatus) || IsDebtPaymentMethod(paymentMethod);
        }

        private static bool CanRefundOrder(string? orderStatus, string? transactionStatus)
        {
            return IsCanceledOrderStatus(orderStatus)
                && IsSuccessfulTransactionStatus(transactionStatus);
        }

        private static bool ShouldCallRefundGateway(string? transactionStatus)
        {
            return IsSuccessfulTransactionStatus(transactionStatus);
        }

        private static string ResolveRefundGatewaySkipReason(TicketDetailRawData? detail, string? paymentMethod)
        {
            if (IsSuccessfulOrderStatus(detail?.OrderStatus)
                && IsDebtPaymentMethod(paymentMethod)
                && !IsSuccessfulTransactionStatus(detail?.TransactionStatus))
            {
                return "B2B_DEBT paid order without successful transaction";
            }

            return "TransactionStatus is not SUCCESS";
        }

        private static bool IsSuccessfulOrderStatus(string? orderStatus)
        {
            return NormalizeCode(orderStatus) == "PAID";
        }

        private static bool IsFailedOrderStatus(string? orderStatus)
        {
            return NormalizeCode(orderStatus) == "FAILED";
        }

        private static bool IsCanceledOrderStatus(string? orderStatus)
        {
            return NormalizeCode(orderStatus) == "CANCELED";
        }

        private static bool IsSuccessfulTransactionStatus(string? transactionStatus)
        {
            return NormalizeCode(transactionStatus) == "SUCCESS";
        }

        private static bool IsDebtPaymentMethod(string? paymentMethod)
        {
            return NormalizeCode(paymentMethod) == "B2B_DEBT";
        }

        private static string ResolveCustomerName(string? customerName, string? buyerName)
        {
            if (!string.IsNullOrWhiteSpace(buyerName))
            {
                return buyerName.Trim();
            }

            return customerName?.Trim() ?? string.Empty;
        }

        private static string ResolvePaymentMethod(string? gatewayPaymentMethod, string? orderPaymentMethod)
        {
            if (!string.IsNullOrWhiteSpace(gatewayPaymentMethod))
            {
                return gatewayPaymentMethod.Trim();
            }

            return orderPaymentMethod?.Trim() ?? string.Empty;
        }

        private static decimal ConvertAmountValue(object value)
        {
            return value == null || value == DBNull.Value ? 0m : Convert.ToDecimal(value);
        }

        private static string NormalizeCode(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();
        }

        private static string FormatDateTime(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("dd/MM/yyyy HH:mm") : string.Empty;
        }
    }
}
