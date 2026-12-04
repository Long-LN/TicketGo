using DataAccess.Ticket.DAO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.Admin;
using Service.Admin.IService;
using System.Text.Json;

namespace Service.Admin.Service;

public sealed class LocalWebOrderService(ILocalWebOrderDAO dao) : ILocalWebOrderService
{
    public Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> CancellationRequestsAsync(int page, CancellationToken cancellationToken)
    {
        if (page is < 1 or > 100000)
        {
            return Task.FromResult((400, new DataResponsive<JsonElement?>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)));
        }
        return ReadAsync(() => dao.CancellationRequestsAsync(page, cancellationToken), cancellationToken);
    }

    public Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> DecideCancellationAsync(LocalWebCancellationDecision request, int actorId, string actor, CancellationToken cancellationToken)
    {
        var invalid = new DataResponsive<JsonElement?>();
        if (request.OrderId == Guid.Empty || request.RequestId == Guid.Empty || actorId <= 0 || string.IsNullOrWhiteSpace(actor))
        {
            return Task.FromResult((400, invalid.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)));
        }
        var note = request.Note?.Trim();
        var reference = request.Reference?.Trim();
        if (request.State is not ("APPROVED" or "REJECTED" or "REFUNDED"))
        {
            return Task.FromResult((400, invalid.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)));
        }
        if (request.State == "REFUNDED")
        {
            if (string.IsNullOrEmpty(reference) || reference.Length > 100 || reference.Any(char.IsControl))
            {
                return Task.FromResult((400, invalid.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Nhập mã tham chiếu hoàn tiền hợp lệ.")));
            }
            note = null;
        }
        else
        {
            if (string.IsNullOrEmpty(note) || note.Length > 255 || note.Any(char.IsControl))
            {
                return Task.FromResult((400, invalid.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Nhập lý do xử lý hợp lệ.")));
            }
            reference = null;
        }
        return ReadAsync(() => dao.DecideCancellationAsync(request.OrderId, request.RequestId, request.State, note, reference, actorId, actor, cancellationToken), cancellationToken);
    }

    public Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> ListAsync(int page, CancellationToken cancellationToken)
    {
        if (page < 1 || page > 100000) return Task.FromResult((400, new DataResponsive<JsonElement?>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)));
        return ReadAsync(() => dao.ListAsync(page, cancellationToken), cancellationToken);
    }
    public Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> ConfirmAsync(LocalWebOrderConfirmRequest request, int actorId, string actor, CancellationToken cancellationToken)
    {
        if (request.OrderId == Guid.Empty || request.RequestId == Guid.Empty || request.Revision <= 0 || request.Amount < 0 || actorId <= 0 || string.IsNullOrWhiteSpace(actor)
            || string.IsNullOrWhiteSpace(request.Reference) || request.Reference.Length > 100 || request.Reference.Any(char.IsControl)
            || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length > 255 || request.Reason.Any(char.IsControl))
            return Task.FromResult((400, new DataResponsive<JsonElement?>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)));
        return ReadAsync(() => dao.ConfirmAsync(request.OrderId, request.RequestId, request.Revision, actorId, actor, request.Amount, request.Reference.Trim(), request.Reason.Trim(), cancellationToken), cancellationToken);
    }
    public Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> GateGrantsAsync(CancellationToken cancellationToken)
        => ReadAsync(() => dao.GateGrantsAsync(cancellationToken), cancellationToken);

    public Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> RevokeAsync(LocalWebTicketRevokeRequest request, int actorId, string actor, CancellationToken cancellationToken)
    {
        if (request.TicketId == Guid.Empty || request.RequestId == Guid.Empty || actorId <= 0 || string.IsNullOrWhiteSpace(actor)
            || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length > 255 || request.Reason.Any(char.IsControl))
            return Task.FromResult((400, new DataResponsive<JsonElement?>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)));
        return ReadAsync(() => dao.RevokeAsync(request.TicketId, request.RequestId, request.Reason.Trim(), actorId, actor, cancellationToken), cancellationToken);
    }

    public Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> SetGateGrantAsync(LocalWebGateGrantRequest request, int actorId, string actor, CancellationToken cancellationToken)
    {
        if (request.StaffId <= 0 || request.ScheduleId <= 0 || request.RequestId == Guid.Empty || actorId <= 0 || string.IsNullOrWhiteSpace(actor)
            || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length > 255 || request.Reason.Any(char.IsControl)
            || request.ExpiresAtUtc <= DateTimeOffset.UtcNow || request.ExpiresAtUtc > DateTimeOffset.UtcNow.AddDays(7))
            return Task.FromResult((400, new DataResponsive<JsonElement?>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)));
        return ReadAsync(() => dao.SetGateGrantAsync(request.StaffId, request.ScheduleId, request.Active, request.ExpiresAtUtc.UtcDateTime, request.RequestId, request.Reason.Trim(), actorId, actor, cancellationToken), cancellationToken);
    }

    public Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> VnpayAttemptAsync(Guid orderId, int actorId, string actor, CancellationToken cancellationToken)
    {
        if (orderId == Guid.Empty || actorId <= 0 || string.IsNullOrWhiteSpace(actor))
        {
            return Task.FromResult((400, new DataResponsive<JsonElement?>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)));
        }
        return ReadAsync(() => dao.VnpayAttemptAsync(orderId, actorId, actor, cancellationToken), cancellationToken);
    }

    private static async Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> ReadAsync(Func<Task<(int HttpStatus, int Code, string Message, string? Json)>> action, CancellationToken cancellationToken)
    {
        var result = new DataResponsive<JsonElement?>();
        try
        {
            var response = await action();
            if (response.HttpStatus != 200 || response.Code != 1)
            {
                result.ResponseCode = response.Code; result.Description = response.Message;
                return (response.HttpStatus, result);
            }
            var data = JsonSerializer.Deserialize<JsonElement>(response.Json ?? "null");
            if (data.ValueKind != JsonValueKind.Object) throw new InvalidOperationException("Missing local order response.");
            return (200, result.returnData(data, EResponseCode.SUCCESS));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception)
        {
            NLogLogger.LogWarning("Local web order dependency failed; payload omitted.");
            return (503, result.returnData(EResponseCode.EXCEPTION));
        }
    }
}
