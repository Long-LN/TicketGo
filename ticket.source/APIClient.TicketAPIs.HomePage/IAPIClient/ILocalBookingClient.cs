using Lib.Utils;
using Model.HomePage;

namespace APIClient.TicketAPIs.HomePage.IAPIClient;

public interface ILocalBookingClient
{
    Task<(int StatusCode, DataResponsive<LocalVoucherPreview> Result)> VoucherPreviewAsync(LocalOrderRequest request, string token, CancellationToken cancellationToken);
    Task<(int StatusCode, DataResponsive<LocalVnpayAttempt> Result)> VnpayAttemptAsync(Guid orderId, LocalVnpayPrepareRequest? request, string token, CancellationToken cancellationToken);
    Task<(int StatusCode, DataResponsive<LocalVietQrAttempt> Result)> VietQrAttemptAsync(Guid orderId, string token, CancellationToken cancellationToken);
    Task<(int StatusCode, DataResponsive<List<LocalBookingSchedule>> Result)> SchedulesAsync(int showId, CancellationToken cancellationToken);
    Task<(int StatusCode, DataResponsive<LocalBookingSnapshot> Result)> SnapshotAsync(int scheduleId, string? token, CancellationToken cancellationToken);
    Task<(int StatusCode, DataResponsive<LocalBookingSnapshot> Result)> SelectionAsync(LocalBookingSelectionRequest request, string token, CancellationToken cancellationToken);
    Task<(int StatusCode, DataResponsive<LocalBookingSnapshot> Result)> ReleaseAsync(LocalBookingReleaseRequest request, string token, CancellationToken cancellationToken);
    Task<(int StatusCode, DataResponsive<LocalOrder> Result)> OrderAsync(string operation, LocalOrderRequest request, string token, CancellationToken cancellationToken);
    Task<(int StatusCode, DataResponsive<LocalOrderPage> Result)> OrdersAsync(int page, string token, CancellationToken cancellationToken);
    Task<(int StatusCode, DataResponsive<LocalOrderPage> Result)> TicketOrdersAsync(int page, string filter, string token, CancellationToken cancellationToken);
}
