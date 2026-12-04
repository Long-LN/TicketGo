using System.Collections.Concurrent;

namespace SignalRHub.Ticket.Services
{
    public class SeatSelectionSession
    {
        public string ConnectionId { get; set; } = string.Empty;
        public int ShowId { get; set; }
        public int ScheduleId { get; set; }
        public List<string> SelectedSeats { get; set; } = new();
        public DateTime ExpireAt { get; set; }
    }

    public interface ISeatSelectionService
    {
        SeatSelectionSession? GetSession(string connectionId);
        void UpdateSession(string connectionId, int showId, int scheduleId);
        List<string> GetAllSelectedSeatsForSchedule(int scheduleId);
        bool TrySelectSeat(string connectionId, int showId, int scheduleId, string seatId);
        bool DeselectSeat(string connectionId, int showId, int scheduleId, string seatId);
        List<string> RemoveSessionAndGetSeats(string connectionId);
        void KeepAlive(string connectionId);
        IEnumerable<SeatSelectionSession> RemoveExpiredSessions(TimeSpan timeout);

        // Admin method - no seat limit, same timeout rules
        bool TrySelectSeatAdmin(string connectionId, int showId, int scheduleId, string seatId);
    }
}
