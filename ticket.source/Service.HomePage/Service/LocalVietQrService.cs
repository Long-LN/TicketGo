using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.HomePage;
using System.Text.Json;

namespace Service.HomePage.Service;

public sealed class LocalVietQrService(LocalVietQrDAOImpl dao, LocalSepayAccount sepay)
{
    public async Task<(int Status, DataResponsive<LocalVietQrAttempt> Result)> GetOwnAsync(int userId, string sessionId,
        Guid orderId, CancellationToken cancellationToken)
    {
        var result = new DataResponsive<LocalVietQrAttempt>();
        if (userId <= 0 || !Guid.TryParseExact(sessionId, "D", out var session))
            return (401, result.returnData(EResponseCode.ACCESSTOKEN_INVALID));
        if (orderId == Guid.Empty)
            return (400, result.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));

        try
        {
            var response = await dao.GetOwnAsync(userId, session, orderId, cancellationToken);
            if (response.Status != 200 || response.Code != 1)
            {
                result.ResponseCode = response.Code;
                result.Description = response.Message;
                return (response.Status, result);
            }

            var attempt = JsonSerializer.Deserialize<LocalVietQrAttempt>(response.Json ?? "null");
            if (attempt == null || attempt.OrderId != orderId)
                throw new InvalidOperationException("Invalid local VietQR attempt response.");
            if (attempt.Mode == "SEPAY_FIXTURE")
                return (410, result.returnData(EResponseCode.DATA_NOT_FOUND));
            if (attempt.Mode != "SEPAY_LIVE")
                throw new InvalidOperationException("Invalid local VietQR attempt mode.");
            if (attempt.CanPay && attempt.Payee == sepay.Payee)
                attempt.PaymentPayload = LocalVietQrPayload.CreateMbTransfer(sepay.Payee, attempt.AmountVnd, attempt.TransferCode);
            return (200, result.returnData(attempt, EResponseCode.SUCCESS));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            NLogLogger.LogWarning("Local VietQR attempt dependency failed; payload omitted.");
            return (503, result.returnData(EResponseCode.EXCEPTION));
        }
    }
}
