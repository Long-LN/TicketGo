using DataAccess.Ticket.DAO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.HomePage;
using Service.HomePage.IService;
using System.Text.Json;

namespace Service.HomePage.Service;

public sealed class LocalBookingService : ILocalBookingService
{
    private readonly ILocalBookingDAO dao;
    private readonly IHomePageDAO homePageDao;

    public LocalBookingService(ILocalBookingDAO dao, IHomePageDAO homePageDao)
    {
        this.dao = dao;
        this.homePageDao = homePageDao;
    }

    public async Task<DataResponsive<List<LocalBookingSchedule>>> GetSchedulesAsync(int showId, CancellationToken cancellationToken)
    {
        var response = new DataResponsive<List<LocalBookingSchedule>>();
        if (showId <= 0)
        {
            return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
        }
        try
        {
            // This existing M1 DAO reads schedule rows. The legacy Ticket DTO
            // expects SchedulesJson, which the local B2C routine does not return.
            var result = await homePageDao.GetShowSchedulesAsync(showId, cancellationToken);
            if (result.ResponseCode <= 0)
            {
                return response.returnData(EResponseCode.EXCEPTION);
            }
            var schedules = result.Schedules.Where(item => item.ShowID == showId && item.EndTime > DateTime.Now && item.Status is not "ENDED" and not "CANCELED")
                .Select(item => new LocalBookingSchedule
                {
                    ScheduleId = item.ScheduleId, ShowId = item.ShowID, ShowName = item.ShowName,
                    StartTime = item.StartTime, EndTime = item.EndTime, Status = item.Status
                }).OrderBy(item => item.StartTime).ThenBy(item => item.ScheduleId).ToList();
            return response.returnData(schedules, EResponseCode.SUCCESS);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            NLogLogger.LogWarning("Local booking schedule dependency failed; payload omitted.");
            return response.returnData(EResponseCode.EXCEPTION);
        }
    }

    public async Task<(int HttpStatus, DataResponsive<LocalBookingSnapshot> Result)> ExecuteAsync(LocalBookingOperation operation, int userId, string sessionId, int scheduleId, int[]? seatIds, Guid holdId, Guid requestId, long expectedRevision, CancellationToken cancellationToken)
    {
        var result = new DataResponsive<LocalBookingSnapshot>();
        if (operation != LocalBookingOperation.Snapshot || userId != 0)
        {
            if (userId <= 0 || !Guid.TryParseExact(sessionId, "D", out _))
            {
                result.returnData(EResponseCode.ACCESSTOKEN_INVALID);
                return (401, result);
            }
        }
        if (operation != LocalBookingOperation.Release && scheduleId <= 0)
        {
            result.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            return (400, result);
        }
        if (operation != LocalBookingOperation.Snapshot)
        {
            if (requestId == Guid.Empty || expectedRevision < 0)
            {
                result.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
                return (400, result);
            }
        }
        if (operation == LocalBookingOperation.Release && holdId == Guid.Empty)
        {
            result.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            return (400, result);
        }
        if (operation == LocalBookingOperation.Selection)
        {
            if (seatIds == null || seatIds.Any(id => id <= 0) || seatIds.Distinct().Count() != seatIds.Length)
            {
                result.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
                return (400, result);
            }
        }
        try
        {
            var response = await dao.ExecuteAsync(operation, userId, sessionId, scheduleId, seatIds, holdId, requestId, expectedRevision, cancellationToken);
            if (response.HttpStatus != 200 || response.ResponseCode != EResponseCode.SUCCESS.Id)
            {
                result.ResponseCode = response.ResponseCode;
                result.Description = response.Message;
                return (response.HttpStatus, result);
            }
            var snapshot = JsonSerializer.Deserialize<LocalBookingSnapshot>(response.SnapshotJson ?? "null");
            if (snapshot == null)
            {
                throw new InvalidOperationException("Missing booking snapshot.");
            }
            result.returnData(snapshot, EResponseCode.SUCCESS);
            return (200, result);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            NLogLogger.LogWarning("Local booking dependency failed; payload omitted.");
            result.returnData(EResponseCode.EXCEPTION);
            return (503, result);
        }
    }

    public async Task ExpireAsync(CancellationToken cancellationToken)
    {
        await dao.ExpireAsync(cancellationToken);
    }
}
