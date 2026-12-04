using DataAccess.Ticket.DAO;
using Lib.Utils;
using Model.HomePage;

namespace Service.HomePage.IService;

public interface ILocalBookingService
{
    Task<DataResponsive<List<LocalBookingSchedule>>> GetSchedulesAsync(int showId, CancellationToken cancellationToken);
    Task<(int HttpStatus, DataResponsive<LocalBookingSnapshot> Result)> ExecuteAsync(LocalBookingOperation operation, int userId, string sessionId, int scheduleId, int[]? seatIds, Guid holdId, Guid requestId, long expectedRevision, CancellationToken cancellationToken);
    Task ExpireAsync(CancellationToken cancellationToken);
}
