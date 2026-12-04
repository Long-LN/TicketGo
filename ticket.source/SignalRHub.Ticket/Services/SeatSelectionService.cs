using System.Collections.Concurrent;

namespace SignalRHub.Ticket.Services
{
    public class SeatSelectionService : ISeatSelectionService
    {
        private readonly ConcurrentDictionary<string, SeatSelectionSession> _sessions = new();
        // Seat ownership and session lists must be checked and changed atomically across connections.
        private readonly object _syncRoot = new();

        public SeatSelectionSession? GetSession(string connectionId)
        {
            lock (_syncRoot)
            {
                if (_sessions.TryGetValue(connectionId, out var session))
                {
                    return new SeatSelectionSession
                    {
                        ConnectionId = session.ConnectionId,
                        ShowId = session.ShowId,
                        ScheduleId = session.ScheduleId,
                        SelectedSeats = new List<string>(session.SelectedSeats),
                        ExpireAt = session.ExpireAt
                    };
                }
                return null;
            }
        }

        public void UpdateSession(string connectionId, int showId, int scheduleId)
        {
            lock (_syncRoot)
            {
                var session = _sessions.GetOrAdd(connectionId, _ =>
                {
                    return new SeatSelectionSession
                    {
                        ConnectionId = connectionId,
                        ShowId = showId,
                        ScheduleId = scheduleId,
                        ExpireAt = DateTime.UtcNow.AddMinutes(10)
                    };
                });

                if (session.ScheduleId != scheduleId || session.ShowId != showId)
                {
                    session.ShowId = showId;
                    session.ScheduleId = scheduleId;
                    session.SelectedSeats.Clear();
                    session.ExpireAt = DateTime.UtcNow.AddMinutes(10);
                }
            }
        }

        public List<string> GetAllSelectedSeatsForSchedule(int scheduleId)
        {
            lock (_syncRoot)
            {
                var seats = new List<string>();
                foreach (var session in _sessions.Values)
                {
                    if (session.ScheduleId == scheduleId)
                    {
                        seats.AddRange(session.SelectedSeats);
                    }
                }
                return seats;
            }
        }

        public bool TrySelectSeat(string connectionId, int showId, int scheduleId, string seatId)
        {
            lock (_syncRoot)
            {
                if (string.IsNullOrWhiteSpace(seatId) ||
                    !_sessions.TryGetValue(connectionId, out var session) ||
                    session.ShowId != showId || session.ScheduleId != scheduleId ||
                    session.ExpireAt <= DateTime.UtcNow)
                {
                    return false;
                }

                if (session.SelectedSeats.Contains(seatId))
                {
                    return true;
                }

                if (session.SelectedSeats.Count >= 10)
                {
                    return false;
                }

                foreach (var otherSession in _sessions.Values)
                {
                    if (otherSession.ConnectionId != connectionId && otherSession.ScheduleId == scheduleId &&
                        otherSession.SelectedSeats.Contains(seatId))
                    {
                        return false;
                    }
                }

                session.SelectedSeats.Add(seatId);
                return true;
            }
        }

        public bool DeselectSeat(string connectionId, int showId, int scheduleId, string seatId)
        {
            lock (_syncRoot)
            {
                return _sessions.TryGetValue(connectionId, out var session) &&
                    session.ShowId == showId && session.ScheduleId == scheduleId &&
                    session.SelectedSeats.Remove(seatId);
            }
        }

        public List<string> RemoveSessionAndGetSeats(string connectionId)
        {
            lock (_syncRoot)
            {
                if (_sessions.TryRemove(connectionId, out var session))
                {
                    return session.SelectedSeats;
                }
                return new List<string>();
            }
        }

        public void KeepAlive(string connectionId)
        {
            lock (_syncRoot)
            {
                if (_sessions.TryGetValue(connectionId, out var session))
                {
                    session.ExpireAt = DateTime.UtcNow.AddMinutes(10);
                }
            }
        }

        public IEnumerable<SeatSelectionSession> RemoveExpiredSessions(TimeSpan timeout)
        {
            lock (_syncRoot)
            {
                var expired = new List<SeatSelectionSession>();
                var now = DateTime.UtcNow;

                foreach (var kvp in _sessions)
                {
                    if (kvp.Value.ExpireAt <= now)
                    {
                        if (_sessions.TryRemove(kvp.Key, out var session))
                        {
                            expired.Add(session);
                        }
                    }
                }
                return expired;
            }
        }

        // ========== Admin method - no seat limit, same timeout ==========

        public bool TrySelectSeatAdmin(string connectionId, int showId, int scheduleId, string seatId)
        {
            lock (_syncRoot)
            {
                if (string.IsNullOrWhiteSpace(seatId) ||
                    !_sessions.TryGetValue(connectionId, out var session) ||
                    session.ShowId != showId || session.ScheduleId != scheduleId ||
                    session.ExpireAt <= DateTime.UtcNow)
                {
                    return false;
                }

                if (session.SelectedSeats.Contains(seatId))
                {
                    return true;
                }

                foreach (var otherSession in _sessions.Values)
                {
                    if (otherSession.ConnectionId != connectionId && otherSession.ScheduleId == scheduleId &&
                        otherSession.SelectedSeats.Contains(seatId))
                    {
                        return false;
                    }
                }

                // No seat limit for admin; ownership uses the same lock as public selection.
                session.SelectedSeats.Add(seatId);
                return true;
            }
        }
    }
}
