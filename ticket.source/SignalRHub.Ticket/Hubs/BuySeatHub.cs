using Lib.Utils;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;

namespace SignalRHub.Ticket.Hubs
{
    public class PaymentSession
    {
        public string ConnectionId { get; set; } = string.Empty;
        public string PaymentCode { get; set; } = string.Empty;
        public long? OrderId { get; set; }
        public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    }

    public class BuySeatHub : Hub
    {
        /// <summary>
        /// Lưu vết các phiên thanh toán đang mở: ConnectionId -> PaymentSession.
        /// Static ConcurrentDictionary dùng chung giữa Hub instances và BackgroundService.
        /// </summary>
        public static readonly ConcurrentDictionary<string, PaymentSession> PaymentSessions = new();

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public BuySeatHub(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public async Task JoinZone(string nameZone)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, nameZone);
        }
        public async Task LeaveZone(string nameZone)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, nameZone);
        }

        public async Task SendSeatUpdate(string nameZone, string seatInfo, bool isOccupied)
        {
            Console.WriteLine($"nameZone: {nameZone}, seatInfo: {seatInfo}, isOccupied: {isOccupied}");
            await Clients.GroupExcept(nameZone, Context.ConnectionId).SendAsync("ReceiveSeatUpdate", seatInfo, isOccupied);
        }

        // Region: Payment Realtime
        public async Task JoinPaymentZone(string orderCode)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, orderCode);

            // Đăng ký theo dõi phiên thanh toán
            PaymentSessions[Context.ConnectionId] = new PaymentSession
            {
                ConnectionId = Context.ConnectionId,
                PaymentCode = orderCode,
                StartedAt = DateTime.UtcNow
            };

            NLogLogger.LogInfo($"Payment session started: ConnectionId={Context.ConnectionId}, PaymentCode={orderCode}");
        }

        public async Task LeavePaymentZone(string orderCode)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, orderCode);
            PaymentSessions.TryRemove(Context.ConnectionId, out _);
        }

        public async Task SendPaymentResult(string orderCode, int status, string message)
        {
            Console.WriteLine($"PaymentCallback received -> orderCode: {orderCode}, status: {status}, message: {message}");

            // Thanh toán đã có kết quả -> xóa khỏi danh sách theo dõi TRƯỚC KHI gửi message
            // Ngăn chặn race condition khi client disconnect (OnDisconnectedAsync) ngay sau khi nhận được message.
            var sessionToRemove = PaymentSessions.Values.FirstOrDefault(s => s.PaymentCode == orderCode);
            if (sessionToRemove != null)
            {
                PaymentSessions.TryRemove(sessionToRemove.ConnectionId, out _);
            }

            await Clients.Group(orderCode).SendAsync("ReceivePaymentResult", orderCode, status, message);
        }

        /// <summary>
        /// Client gọi khi phát hiện popup thanh toán bị đóng bởi user.
        /// Hub sẽ gọi API CancelOrderPayment để update đơn sang FAILED.
        /// </summary>
        public async Task CancelPayment(string paymentCode)
        {
            if (!PaymentSessions.TryGetValue(Context.ConnectionId, out var session) ||
                !string.Equals(session.PaymentCode, paymentCode, StringComparison.Ordinal))
            {
                throw new HubException("Phiên thanh toán không hợp lệ.");
            }

            NLogLogger.LogInfo($"CancelPayment invoked: PaymentCode={paymentCode}, ConnectionId={Context.ConnectionId}");

            if (!await CancelOrderViaApi(paymentCode, "Giao dịch đã bị huỷ do người dùng đóng cửa sổ thanh toán.", 1))
            {
                throw new HubException("Không thể hủy giao dịch lúc này.");
            }

            // Thông báo cho tất cả client trong group biết đơn đã bị huỷ
            await Clients.Group(paymentCode).SendAsync("ReceivePaymentResult", paymentCode, -1, "Giao dịch đã bị huỷ do người dùng đóng cửa sổ thanh toán.");

            // Xoá session tracking
            PaymentSessions.TryRemove(Context.ConnectionId, out _);
        }

        public override Task OnConnectedAsync()
        {
            return base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            // Khi client bị ngắt kết nối đột ngột (tắt tab, mất mạng)
            // -> Tự động hủy đơn nếu đang có phiên thanh toán
            if (PaymentSessions.TryRemove(Context.ConnectionId, out var session))
            {
                NLogLogger.LogInfo($"Client disconnected with active payment session: PaymentCode={session.PaymentCode}");
                await CancelOrderViaApi(session.PaymentCode, "CLIENT_DISCONNECTED", 3);
            }

            await base.OnDisconnectedAsync(exception);
        }

        /// <summary>
        /// Gọi API nội bộ CancelOrderPayment trên APIs.HomePage để cập nhật đơn hàng sang FAILED.
        /// </summary>
        internal async Task<bool> CancelOrderViaApi(string paymentCode, string reason, int cancelledBy)
        {
            try
            {
                var baseUrl = _configuration["AppSettings:HomePageApiUrl"];
                if (string.IsNullOrEmpty(baseUrl))
                {
                    NLogLogger.LogInfo($"HomePageApiUrl is not configured. Cannot cancel order for PaymentCode={paymentCode}");
                    return false;
                }

                var client = _httpClientFactory.CreateClient();
                var requestBody = new { PaymentCode = paymentCode, Reason = reason, CancelledBy = cancelledBy };
                var response = await client.PostAsJsonAsync($"{baseUrl.TrimEnd('/')}/v1.0/CancelOrderPayment", requestBody);

                var result = response.IsSuccessStatusCode
                    ? await response.Content.ReadFromJsonAsync<DataResponsive>()
                    : null;
                if (result?.ResponseCode > 0)
                {
                    NLogLogger.LogInfo($"Order cancelled successfully: PaymentCode={paymentCode}, Reason={reason}, CancelledBy={cancelledBy}");
                    return true;
                }

                var content = await response.Content.ReadAsStringAsync();
                NLogLogger.LogInfo($"Failed to cancel order: PaymentCode={paymentCode}, StatusCode={response.StatusCode}, Response={content}");
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            return false;
        }
    }
}
