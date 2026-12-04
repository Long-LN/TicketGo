using Lib.Utils;
using Microsoft.AspNetCore.SignalR;
using SignalRHub.Ticket.Hubs;

namespace SignalRHub.Ticket.Services
{
    /// <summary>
    /// Background Service quét các phiên thanh toán treo quá 10 phút.
    /// Tự động gọi API hủy đơn hàng để nhả ghế.
    /// </summary>
    public class PaymentTimeoutBackgroundService : BackgroundService
    {
        private readonly IHubContext<BuySeatHub> _hubContext;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        /// <summary>
        /// Thời gian tối đa cho phép 1 phiên thanh toán tồn tại (10 phút).
        /// </summary>
        private static readonly TimeSpan PaymentTimeout = TimeSpan.FromMinutes(10);

        public PaymentTimeoutBackgroundService(
            IHubContext<BuySeatHub> hubContext,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration)
        {
            _hubContext = hubContext;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            NLogLogger.LogInfo("PaymentTimeoutBackgroundService started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

                    var now = DateTime.UtcNow;
                    var expiredSessions = BuySeatHub.PaymentSessions.Values
                        .Where(s => (now - s.StartedAt) > PaymentTimeout)
                        .ToList();

                    foreach (var session in expiredSessions)
                    {
                        NLogLogger.LogInfo($"Payment session timed out: PaymentCode={session.PaymentCode}, StartedAt={session.StartedAt}, Duration={(now - session.StartedAt).TotalMinutes:F1}min");

                        // Gọi API hủy đơn
                        await CancelOrderViaApi(session.PaymentCode, $"Giao dịch đã bị huỷ do quá thời gian thanh toán ({PaymentTimeout.Minutes} phút).");

                        // Thông báo cho client biết đã hết thời gian
                        await _hubContext.Clients.Group(session.PaymentCode)
                            .SendAsync("ReceivePaymentResult", session.PaymentCode, -1, $"Giao dịch đã bị huỷ do quá thời gian thanh toán ({PaymentTimeout.Minutes} phút).", stoppingToken);

                        // Xoá session
                        BuySeatHub.PaymentSessions.TryRemove(session.ConnectionId, out _);
                    }
                }
                catch (OperationCanceledException)
                {
                    // Shutdown gracefully
                    break;
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                }
            }

            NLogLogger.LogInfo("PaymentTimeoutBackgroundService stopped.");
        }

        private async Task CancelOrderViaApi(string paymentCode, string reason)
        {
            try
            {
                var baseUrl = _configuration["AppSettings:HomePageApiUrl"];
                if (string.IsNullOrEmpty(baseUrl))
                {
                    NLogLogger.LogInfo($"HomePageApiUrl is not configured. Cannot cancel order for PaymentCode={paymentCode}");
                    return;
                }

                var client = _httpClientFactory.CreateClient();
                var requestBody = new { PaymentCode = paymentCode, Reason = reason, CancelledBy = 2 };
                var response = await client.PostAsJsonAsync($"{baseUrl.TrimEnd('/')}/v1.0/CancelOrderPayment", requestBody);

                if (response.IsSuccessStatusCode)
                {
                    NLogLogger.LogInfo($"Timeout order cancelled: PaymentCode={paymentCode}");
                }
                else
                {
                    var content = await response.Content.ReadAsStringAsync();
                    NLogLogger.LogInfo($"Failed to cancel timed-out order: PaymentCode={paymentCode}, StatusCode={response.StatusCode}, Response={content}");
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
        }
    }
}
