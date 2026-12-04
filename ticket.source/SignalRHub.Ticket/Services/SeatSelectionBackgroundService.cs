using Microsoft.AspNetCore.SignalR;
using SignalRHub.Ticket.Hubs;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SignalRHub.Ticket.Services
{
    public class SeatSelectionBackgroundService : BackgroundService
    {
        private readonly ISeatSelectionService _seatService;
        private readonly IHubContext<SeatSelectionHub> _hubContext;
        private readonly ILogger<SeatSelectionBackgroundService> _logger;

        public SeatSelectionBackgroundService(
            ISeatSelectionService seatService,
            IHubContext<SeatSelectionHub> hubContext,
            ILogger<SeatSelectionBackgroundService> logger)
        {
            _seatService = seatService;
            _hubContext = hubContext;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

                    var expiredSessions = _seatService.RemoveExpiredSessions(TimeSpan.FromMinutes(10));
                    foreach (var session in expiredSessions)
                    {
                        await _hubContext.Clients.Client(session.ConnectionId).SendAsync("Timeout", stoppingToken);

                        var groupName = $"Show_{session.ShowId}_Schedule_{session.ScheduleId}";
                        foreach (var seat in session.SelectedSeats)
                        {
                            await _hubContext.Clients.Group(groupName).SendAsync("SeatDeselected", seat);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in SeatSelectionBackgroundService");
                }
            }
        }
    }
}
