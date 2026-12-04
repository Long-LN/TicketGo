using DataAccess.Ticket.DAO;
using Lib.Utils;
using Model.AppCheckIn;
using System.Text.Json;

namespace Service.AppCheckIn.Interfaces;

public interface ILocalGateService
{
    Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> LoginAsync(LocalGateLogin request, CancellationToken cancellationToken);
    Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> ExecuteAsync(LocalGateOperation operation, string token, LocalGateScan request, int page, CancellationToken cancellationToken);
    Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> ReadAsync(string operation, string token, int scheduleId, string? keyword, long eventId, int page, CancellationToken cancellationToken);
}
