using Microsoft.AspNetCore.SignalR;
using SignalRHub.Ticket.Services;
using System.Threading.Tasks;

namespace SignalRHub.Ticket.Hubs
{
    public class SeatSelectionHub : Hub
    {
        private readonly ISeatSelectionService _seatService;

        public SeatSelectionHub(ISeatSelectionService seatService)
        {
            _seatService = seatService;
        }

        public async Task JoinShow(int showId, int scheduleId)
        {
            var groupName = GetGroupName(showId, scheduleId);
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

            _seatService.UpdateSession(Context.ConnectionId, showId, scheduleId);

            var selectedSeats = _seatService.GetAllSelectedSeatsForSchedule(scheduleId);
            await Clients.Caller.SendAsync("LoadSelectedSeats", selectedSeats);

            var session = _seatService.GetSession(Context.ConnectionId);
            if (session != null)
            {
                var remainingSeconds = (int)(session.ExpireAt - DateTime.UtcNow).TotalSeconds;
                if (remainingSeconds < 0) remainingSeconds = 0;
                await Clients.Caller.SendAsync("SyncTimer", remainingSeconds);
            }
        }

        public async Task<bool> SelectSeat(int showId, int scheduleId, string seatId)
        {
            bool success = _seatService.TrySelectSeat(Context.ConnectionId, showId, scheduleId, seatId);
            if (success)
            {
                var groupName = GetGroupName(showId, scheduleId);
                await Clients.GroupExcept(groupName, Context.ConnectionId).SendAsync("SeatSelected", seatId);
                return true;
            }

            return false;
        }

        public async Task DeselectSeat(int showId, int scheduleId, string seatId)
        {
            if (_seatService.DeselectSeat(Context.ConnectionId, showId, scheduleId, seatId))
            {
                var groupName = GetGroupName(showId, scheduleId);
                await Clients.GroupExcept(groupName, Context.ConnectionId).SendAsync("SeatDeselected", seatId);
            }
        }

        public async Task LeaveShow(int showId, int scheduleId)
        {
            var groupName = GetGroupName(showId, scheduleId);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

            var releasedSeats = _seatService.RemoveSessionAndGetSeats(Context.ConnectionId);
            foreach (var seat in releasedSeats)
            {
                await Clients.Group(groupName).SendAsync("SeatDeselected", seat);
            }
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var session = _seatService.GetSession(Context.ConnectionId);
            if (session != null)
            {
                var releasedSeats = _seatService.RemoveSessionAndGetSeats(Context.ConnectionId);
                var groupName = GetGroupName(session.ShowId, session.ScheduleId);
                foreach (var seat in releasedSeats)
                {
                    await Clients.Group(groupName).SendAsync("SeatDeselected", seat);
                }
            }

            await base.OnDisconnectedAsync(exception);
        }

        // ========== Admin methods - no seat limit, same timeout ==========

        public async Task<bool> SelectSeatAdmin(int showId, int scheduleId, string seatId)
        {
            bool success = _seatService.TrySelectSeatAdmin(Context.ConnectionId, showId, scheduleId, seatId);
            if (success)
            {
                var groupName = GetGroupName(showId, scheduleId);
                await Clients.GroupExcept(groupName, Context.ConnectionId).SendAsync("SeatSelected", seatId);
                return true;
            }

            return false;
        }

        public async Task DeselectSeatAdmin(int showId, int scheduleId, string seatId)
        {
            if (_seatService.DeselectSeat(Context.ConnectionId, showId, scheduleId, seatId))
            {
                var groupName = GetGroupName(showId, scheduleId);
                await Clients.GroupExcept(groupName, Context.ConnectionId).SendAsync("SeatDeselected", seatId);
            }
        }

        private string GetGroupName(int showId, int scheduleId)
        {
            return $"Show_{showId}_Schedule_{scheduleId}";
        }
    }
}
