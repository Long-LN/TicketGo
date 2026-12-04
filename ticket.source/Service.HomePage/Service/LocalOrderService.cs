using DataAccess.Ticket.DAO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.HomePage;
using Service.HomePage.IService;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;

namespace Service.HomePage.Service;

public sealed class LocalOrderService(ILocalOrderDAO dao, IConfiguration? configuration = null) : ILocalOrderService
{
    public Task<(int HttpStatus, DataResponsive<LocalOrder> Result)> ExecuteAsync(LocalOrderOperation operation, int userId, string sessionId, LocalOrderRequest request, CancellationToken cancellationToken)
    {
        var target = operation == LocalOrderOperation.Create ? request.HoldId : request.OrderId;
        if (operation == LocalOrderOperation.List || !Enum.IsDefined(operation) || target == Guid.Empty || request.Revision < 0 ||
            (operation != LocalOrderOperation.Get && request.RequestId == Guid.Empty))
            return Task.FromResult((400, new DataResponsive<LocalOrder>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)));
        var voucherCode = operation == LocalOrderOperation.Create ? request.VoucherCode?.Trim().ToUpperInvariant() : null;
        if (!string.IsNullOrEmpty(voucherCode))
        {
            if (configuration?.GetValue<bool>("Ticket:Local:Enabled") != true || configuration?.GetValue<bool>("Ticket:Local:VouchersEnabled") != true)
                return Task.FromResult((404, new DataResponsive<LocalOrder>().returnData(EResponseCode.DATA_NOT_FOUND)));
            if (!Regex.IsMatch(voucherCode, "^[A-Z0-9_-]{1,50}$", RegexOptions.CultureInvariant))
                return Task.FromResult((400, new DataResponsive<LocalOrder>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)));
        }
        return RunAsync<LocalOrder>(userId, sessionId, () => operation == LocalOrderOperation.Create && !string.IsNullOrEmpty(voucherCode)
            ? dao.VoucherAsync(false, userId, sessionId, target, request.RequestId, request.Revision, voucherCode, cancellationToken)
            : dao.ExecuteAsync(operation, userId, sessionId, target, request.RequestId, request.Revision, 1, cancellationToken), cancellationToken);
    }

    public Task<(int HttpStatus, DataResponsive<LocalOrderPage> Result)> ListAsync(int userId, string sessionId, int page, CancellationToken cancellationToken)
    {
        if (page < 1 || page > 100000)
            return Task.FromResult((400, new DataResponsive<LocalOrderPage>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)));
        return RunAsync<LocalOrderPage>(userId, sessionId,
            () => dao.ExecuteAsync(LocalOrderOperation.List, userId, sessionId, Guid.Empty, Guid.Empty, 0, page, cancellationToken), cancellationToken);
    }

    public Task<(int HttpStatus, DataResponsive<LocalOrderPage> Result)> TicketOrdersAsync(int userId, string sessionId, int page, string filter, CancellationToken cancellationToken)
    {
        if (page is < 1 or > 100000 || filter is not ("all" or "success" or "pending"))
        {
            return Task.FromResult((400, new DataResponsive<LocalOrderPage>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)));
        }
        return RunAsync<LocalOrderPage>(userId, sessionId, () => dao.TicketOrdersAsync(userId, sessionId, page, filter, cancellationToken), cancellationToken);
    }

    public Task<(int HttpStatus, DataResponsive<LocalOrder> Result)> RequestCancellationAsync(int userId, string sessionId, LocalOrderRequest request, CancellationToken cancellationToken)
    {
        if (request.OrderId == Guid.Empty || request.RequestId == Guid.Empty)
        {
            return Task.FromResult((400, new DataResponsive<LocalOrder>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)));
        }
        var reason = request.Reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length > 1000 || reason.Any(character => char.IsControl(character) && character is not ('\n' or '\r' or '\t')))
        {
            return Task.FromResult((400, new DataResponsive<LocalOrder>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng nhập lý do hủy vé hợp lệ.")));
        }
        return RunAsync<LocalOrder>(userId, sessionId, () => dao.RequestCancellationAsync(userId, sessionId, request.OrderId, request.RequestId, reason, cancellationToken), cancellationToken);
    }

    public async Task<(int HttpStatus, DataResponsive<LocalVoucherPreview> Result)> PreviewVoucherAsync(int userId, string sessionId, LocalOrderRequest request, CancellationToken cancellationToken)
    {
        var result = new DataResponsive<LocalVoucherPreview>();
        if (configuration?.GetValue<bool>("Ticket:Local:Enabled") != true || configuration?.GetValue<bool>("Ticket:Local:VouchersEnabled") != true) return (404, result.returnData(EResponseCode.DATA_NOT_FOUND));
        if (userId <= 0 || !Guid.TryParseExact(sessionId,"D",out _)) return (401,result.returnData(EResponseCode.ACCESSTOKEN_INVALID));
        var code = request?.VoucherCode?.Trim().ToUpperInvariant() ?? "";
        if (request == null || request.HoldId == Guid.Empty || request.Revision < 0 || !Regex.IsMatch(code,"^[A-Z0-9_-]{1,50}$",RegexOptions.CultureInvariant)) return (400,result.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        try
        {
            var response = await dao.VoucherAsync(true,userId,sessionId,request.HoldId,Guid.Empty,request.Revision,code,cancellationToken);
            if (response.HttpStatus != 200 || response.ResponseCode != 1) { result.ResponseCode=response.ResponseCode;result.Description=response.Message;return(response.HttpStatus,result); }
            var data = JsonSerializer.Deserialize<LocalVoucherPreview>(response.Json ?? "null");
            if (data == null) throw new InvalidOperationException("Missing local voucher projection");
            return (200,result.returnData(data,EResponseCode.SUCCESS));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception) { return (503,result.returnData(EResponseCode.EXCEPTION)); }
    }

    private async Task<(int HttpStatus, DataResponsive<T> Result)> RunAsync<T>(int userId, string sessionId,
        Func<Task<(int HttpStatus, int ResponseCode, string Message, string? Json)>> action, CancellationToken cancellationToken)
    {
        var result = new DataResponsive<T>();
        if (userId <= 0 || !Guid.TryParseExact(sessionId, "D", out _))
            return (401, result.returnData(EResponseCode.ACCESSTOKEN_INVALID));
        try
        {
            var response = await action();
            if (response.HttpStatus != 200 || response.ResponseCode != 1)
            {
                result.ResponseCode = response.ResponseCode;
                result.Description = response.Message;
                return (response.HttpStatus, result);
            }
            var data = JsonSerializer.Deserialize<T>(response.Json ?? "null");
            if (data == null) throw new InvalidOperationException("Missing local order response.");
            return (200, result.returnData(data, EResponseCode.SUCCESS));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception)
        {
            NLogLogger.LogWarning("Local order dependency failed; payload omitted.");
            return (503, result.returnData(EResponseCode.EXCEPTION));
        }
    }
}
