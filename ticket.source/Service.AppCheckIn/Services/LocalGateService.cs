using DataAccess.Ticket.DAO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.AppCheckIn;
using Service.AppCheckIn.Interfaces;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Service.AppCheckIn.Services;

public sealed class LocalGateService(ILocalGateDAO dao) : ILocalGateService
{
    public async Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> LoginAsync(LocalGateLogin request, CancellationToken cancellationToken)
    {
        var result = new DataResponsive<JsonElement?>();
        if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Length > 100 || string.IsNullOrEmpty(request.Password) || request.Password.Length > 200)
            return (401, result.returnData(EResponseCode.ACCESSTOKEN_INVALID));
        try
        {
            var credential = await dao.FindCredentialAsync(request.Username.Trim(), cancellationToken);
            // Staff credentials retain the existing CMS local hash contract;
            // customer PBKDF2/session identity is never accepted as staff.
            var supplied = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(request.Password))).ToLowerInvariant();
            var expected = credential?.PasswordHash.ToLowerInvariant() ?? new string('0', 32);
            if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(supplied), Encoding.ASCII.GetBytes(expected)) || credential == null)
                return (401, result.returnData(EResponseCode.ACCESSTOKEN_INVALID));
            var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            var response = await dao.ExecuteAsync(LocalGateOperation.CreateSession, Hash(token), 0, "", Guid.Empty, 1, credential.Value.StaffId, credential.Value.PasswordHash, cancellationToken);
            if (response.HttpStatus != 200 || response.Code != 1) return Error(response);
            using var document = JsonDocument.Parse(response.Json ?? "null");
            var expires = document.RootElement.GetProperty("ExpiresAtUtc").GetString();
            return (200, result.returnData(JsonSerializer.SerializeToElement(new { AccessToken = token, ExpiresAtUtc = expires }), EResponseCode.SUCCESS));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception) { return DependencyFailure(); }
    }

    public async Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> ReadAsync(string operation, string token, int scheduleId, string? keyword, long eventId, int page, CancellationToken cancellationToken)
    {
        var result = new DataResponsive<JsonElement?>();
        if (!Regex.IsMatch(token ?? "", "^[A-Za-z0-9_-]{43}$", RegexOptions.CultureInvariant)) return (401, result.returnData(EResponseCode.ACCESSTOKEN_INVALID));
        if (operation is not ("profile" or "history" or "detail") || page < 1 || page > 100000 || keyword?.Length > 100
            || (operation != "profile" && scheduleId <= 0) || (operation == "detail" && eventId <= 0))
            return (400, result.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        try
        {
            var response = await dao.ReadAsync(operation, Hash(token!), scheduleId, keyword?.Trim() ?? "", eventId, page, cancellationToken);
            if (response.HttpStatus != 200 || response.Code != 1) return Error(response);
            using var document = JsonDocument.Parse(response.Json ?? "null");
            return (200, result.returnData(document.RootElement.Clone(), EResponseCode.SUCCESS));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception) { return DependencyFailure(); }
    }

    public async Task<(int HttpStatus, DataResponsive<JsonElement?> Result)> ExecuteAsync(LocalGateOperation operation, string token, LocalGateScan request, int page, CancellationToken cancellationToken)
    {
        var result = new DataResponsive<JsonElement?>();
        if (!Regex.IsMatch(token, "^[A-Za-z0-9_-]{43}$", RegexOptions.CultureInvariant)) return (401, result.returnData(EResponseCode.ACCESSTOKEN_INVALID));
        if (operation == LocalGateOperation.CreateSession || !Enum.IsDefined(operation) || page < 1 || page > 100000
            || (operation is LocalGateOperation.Validate or LocalGateOperation.Confirm && (!Regex.IsMatch(request.QRCode ?? "", "^LW1-[A-F0-9]{40}$", RegexOptions.CultureInvariant) || request.ScheduleId <= 0))
            || (operation == LocalGateOperation.Confirm && request.RequestId == Guid.Empty)
            || (operation is LocalGateOperation.History or LocalGateOperation.Stats && request.ScheduleId <= 0))
            return (400, result.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        try
        {
            var response = await dao.ExecuteAsync(operation, Hash(token), request.ScheduleId, request.QRCode, request.RequestId, page, 0, "", cancellationToken);
            if (response.HttpStatus != 200 || response.Code != 1) return Error(response);
            var data = JsonSerializer.Deserialize<JsonElement>(response.Json ?? "null");
            if (data.ValueKind != JsonValueKind.Object) throw new InvalidOperationException("Missing local gate result.");
            return (200, result.returnData(data, EResponseCode.SUCCESS));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception) { return DependencyFailure(); }
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(token)));
    private static (int, DataResponsive<JsonElement?>) Error((int HttpStatus, int Code, string Message, string? Json) response)
        => (response.HttpStatus, new() { ResponseCode = response.Code, Description = response.Message });
    private static (int, DataResponsive<JsonElement?>) DependencyFailure()
    {
        NLogLogger.LogWarning("Local gate dependency failed; credentials and QR omitted.");
        return (503, new DataResponsive<JsonElement?>().returnData(EResponseCode.EXCEPTION));
    }
}
