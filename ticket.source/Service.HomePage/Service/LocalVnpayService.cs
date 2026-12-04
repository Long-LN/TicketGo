using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Payments;
using Model.HomePage;
using Service.HomePage.IService;
using System.Text.Json;

namespace Service.HomePage.Service;

public sealed class LocalVnpayService(ILocalVnpayDAO dao, VnpayProtocol protocol) : ILocalVnpayService
{
    public async Task<(int HttpStatus, DataResponsive<LocalVnpayAttempt> Result)> AttemptAsync(int userId, string sessionId, Guid orderId, LocalVnpayPrepareRequest? request, CancellationToken cancellationToken)
    {
        var result = new DataResponsive<LocalVnpayAttempt>();
        if (userId <= 0 || !Guid.TryParseExact(sessionId, "D", out _))
        {
            return (401, result.returnData(EResponseCode.ACCESSTOKEN_INVALID));
        }
        if (orderId == Guid.Empty)
        {
            return (400, result.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        if (request != null && (request.RequestId == Guid.Empty || request.Revision <= 0))
        {
            return (400, result.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var response = await dao.AttemptAsync(userId, sessionId, orderId, request?.RequestId ?? Guid.Empty, request?.Revision ?? 0, request != null, cancellationToken);
            if (response.HttpStatus != 200 || response.Code != 1)
            {
                result.ResponseCode = response.Code;
                result.Description = response.Message;
                return (response.HttpStatus, result);
            }
            var data = JsonSerializer.Deserialize<LocalVnpayAttempt>(response.Json ?? "null");
            if (data == null || data.OrderId != orderId || data.AttemptId == Guid.Empty || data.Mode != "VNPAY_OFFLINE")
            {
                throw new InvalidOperationException("Invalid offline attempt response.");
            }
            // Queries are created after commit, only for prepare. Reads never expose a signature.
            data.SignedQuery = null;
            if (request != null && data.CanPrepare && data.ExpiresAtUtc > DateTimeOffset.UtcNow)
            {
                data.SignedQuery = protocol.CreatePaymentQuery(new(data.TxnRef, data.AmountVnd, data.CreatedAtUtc, data.ExpiresAtUtc));
            }
            return (200, result.returnData(data, EResponseCode.SUCCESS));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            NLogLogger.LogWarning("VNPAY offline attempt dependency failed; payload omitted.");
            return (503, result.returnData(EResponseCode.EXCEPTION));
        }
    }

    public async Task<LocalVnpayAck> ReceiveIpnAsync(string query, CancellationToken cancellationToken)
    {
        var result = protocol.VerifyNotification(query);
        if (result.Error != NotificationError.None || result.Notification == null)
        {
            return new("97", "Invalid offline notification");
        }
        var notification = result.Notification;
        try
        {
            var response = await dao.RecordReceiptAsync(new LocalVnpayReceiptRecord
            {
                TxnRef = notification.TransactionReference,
                MerchantCode = VnpayProtocol.MerchantCode,
                AmountMinor = notification.AmountMinor,
                TransactionNo = notification.TransactionNumber,
                ResponseCode = notification.ResponseCode,
                TransactionStatus = notification.TransactionStatus,
                PayloadHash = notification.Fingerprint,
                PayDateUtc = notification.PayDateUtc?.UtcDateTime
            }, cancellationToken);
            if (response.Code is not ("00" or "01" or "02" or "04" or "97" or "99"))
            {
                return new("99", "Offline dependency failure");
            }
            return new(response.Code, response.Message);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            NLogLogger.LogWarning("VNPAY offline receipt dependency failed; payload omitted.");
            return new("99", "Offline dependency failure");
        }
    }
}
