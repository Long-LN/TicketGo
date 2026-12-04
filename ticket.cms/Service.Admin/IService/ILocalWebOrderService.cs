using Lib.Utils;
using Model.Admin;
using System.Text.Json;

namespace Service.Admin.IService;

public interface ILocalWebOrderService
{
    Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> CancellationRequestsAsync(int page, CancellationToken cancellationToken);
    Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> DecideCancellationAsync(LocalWebCancellationDecision request, int actorId, string actor, CancellationToken cancellationToken);
    Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> VnpayAttemptAsync(Guid orderId, int actorId, string actor, CancellationToken cancellationToken);
    Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> ListAsync(int page, CancellationToken cancellationToken);
    Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> ConfirmAsync(LocalWebOrderConfirmRequest request, int actorId, string actor, CancellationToken cancellationToken);
    Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> GateGrantsAsync(CancellationToken cancellationToken);
    Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> RevokeAsync(LocalWebTicketRevokeRequest request, int actorId, string actor, CancellationToken cancellationToken);
    Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> SetGateGrantAsync(LocalWebGateGrantRequest request, int actorId, string actor, CancellationToken cancellationToken);
}
