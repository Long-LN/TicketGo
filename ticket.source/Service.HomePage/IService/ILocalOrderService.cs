using DataAccess.Ticket.DAO;
using Lib.Utils;
using Model.HomePage;

namespace Service.HomePage.IService;

public interface ILocalOrderService
{
    Task<(int HttpStatus, DataResponsive<LocalOrderPage> Result)> TicketOrdersAsync(int userId, string sessionId, int page, string filter, CancellationToken cancellationToken);
    Task<(int HttpStatus, DataResponsive<LocalOrder> Result)> RequestCancellationAsync(int userId, string sessionId, LocalOrderRequest request, CancellationToken cancellationToken);
    Task<(int HttpStatus, DataResponsive<LocalVoucherPreview> Result)> PreviewVoucherAsync(int userId, string sessionId, LocalOrderRequest request, CancellationToken cancellationToken);
    Task<(int HttpStatus, DataResponsive<LocalOrder> Result)> ExecuteAsync(LocalOrderOperation operation, int userId, string sessionId, LocalOrderRequest request, CancellationToken cancellationToken);
    Task<(int HttpStatus, DataResponsive<LocalOrderPage> Result)> ListAsync(int userId, string sessionId, int page, CancellationToken cancellationToken);
}
