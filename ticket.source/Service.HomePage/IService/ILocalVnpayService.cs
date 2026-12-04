using Lib.Utils;
using Model.HomePage;

namespace Service.HomePage.IService;

public interface ILocalVnpayService
{
    Task<(int HttpStatus, DataResponsive<LocalVnpayAttempt> Result)> AttemptAsync(int userId, string sessionId, Guid orderId, LocalVnpayPrepareRequest? request, CancellationToken cancellationToken);
    Task<LocalVnpayAck> ReceiveIpnAsync(string query, CancellationToken cancellationToken);
}
