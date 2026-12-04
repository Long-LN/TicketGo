using APIClient.LibraryAPIs.IAPIClient;
using APIClient.LibraryAPIs.Models;
using Lib.Utils;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace Service.Admin.Helper
{
    public class TicketCancelEmailService : ITicketCancelEmailService
    {
        private const string EmailStateSent = "SENT";
        private const string EmailStateFailed = "FAILED";
        private const string PendingRefundTemplateName = "pending-refund-ticket";

        private readonly ISendOTPClient sendOTPClient;
        private readonly TicketCancelEmailOptions options;

        public TicketCancelEmailService(ISendOTPClient sendOTPClient, IOptions<TicketCancelEmailOptions> options)
        {
            this.sendOTPClient = sendOTPClient;
            this.options = options.Value ?? new TicketCancelEmailOptions();
        }

        public async Task<TicketCancelEmailResult> SendAsync(TicketCancelEmailMessage message, CancellationToken cancellationToken = default)
        {
            if (!options.Enabled)
            {
                return Failed("Gửi email vé đang bị tắt trong cấu hình.");
            }

            if (message == null || string.IsNullOrWhiteSpace(message.ToEmail))
            {
                return Failed("Khách hàng không có email để nhận thông báo vé.");
            }

            if (string.IsNullOrWhiteSpace(message.TemplateName))
            {
                return Failed("Thiếu cấu hình mẫu email cho luồng vé.");
            }

            try
            {
                var response = await sendOTPClient.SendEmail(new ClientRequest.LibraryAPIs.SendEmail
                {
                    template_name = message.TemplateName.Trim(),
                    toEmail = message.ToEmail.Trim(),
                    manualSubject = string.IsNullOrWhiteSpace(message.ManualSubject) ? null : message.ManualSubject.Trim(),
                    variables = BuildVariables(message)
                });

                if (response == null || string.IsNullOrWhiteSpace(response.error) || !response.error.Equals("success"))
                {
                    NLogLogger.LogWarning(
                        $"Ticket email send failed for template = {message.TemplateName}; recipientEmailPresent = {!string.IsNullOrWhiteSpace(message.ToEmail)}; error = {response?.error}");
                    return Failed(ResolveFailureMessage(message.TemplateName));
                }

                return new TicketCancelEmailResult
                {
                    Success = true,
                    State = EmailStateSent,
                    Message = ResolveSuccessMessage(message.TemplateName)
                };
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Failed(ResolveFailureMessage(message.TemplateName));
            }
        }

        private static object BuildVariables(TicketCancelEmailMessage message)
        {
            var variables = new Dictionary<string, object>
            {
                { "customer_name", message.CustomerName ?? string.Empty },
                { "show_name", message.ShowName ?? string.Empty },
                { "show_time", message.ShowTime ?? string.Empty },
                { "ticket_code", message.TicketCode ?? string.Empty },
                { "booking_time", FormatDateTime(message.BookingTime) },
                { "seat_list", message.SeatList ?? string.Empty },
                { "seat_count", message.SeatCount },
                { "total_refund", FormatCurrency(message.TotalRefundAmount) },
                { "contact_info", NormalizeContactInfo(message.ContactInfo) }
            };

            if (!string.IsNullOrWhiteSpace(message.TransactionCode))
            {
                variables["transaction_code"] = message.TransactionCode.Trim();
            }

            return variables;
        }

        private static string FormatCurrency(decimal amount)
        {
            return string.Format(CultureInfo.GetCultureInfo("vi-VN"), "{0:N0}", amount);
        }

        private static string FormatDateTime(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : string.Empty;
        }

        private static string NormalizeContactInfo(string contactInfo)
        {
            return string.IsNullOrWhiteSpace(contactInfo)
                ? string.Empty
                : contactInfo
                    .Replace("\r\n", " <br></br> ", StringComparison.Ordinal)
                    .Replace("\n", " <br></br> ", StringComparison.Ordinal)
                    .Trim();
        }

        private static TicketCancelEmailResult Failed(string message)
        {
            return new TicketCancelEmailResult
            {
                Success = false,
                State = EmailStateFailed,
                Message = message
            };
        }

        private static string ResolveSuccessMessage(string templateName)
        {
            return string.Equals(templateName, PendingRefundTemplateName, StringComparison.OrdinalIgnoreCase)
                ? "Đã gửi email thông báo chờ hoàn tiền cho khách hàng."
                : "Đã gửi email thông báo hủy vé cho khách hàng.";
        }

        private static string ResolveFailureMessage(string templateName)
        {
            return string.Equals(templateName, PendingRefundTemplateName, StringComparison.OrdinalIgnoreCase)
                ? "Gửi email chờ hoàn tiền thất bại."
                : "Gửi email hủy vé thất bại.";
        }
    }
}
