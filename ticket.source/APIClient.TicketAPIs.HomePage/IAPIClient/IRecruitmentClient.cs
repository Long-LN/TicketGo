using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;

namespace APIClient.TicketAPIs.HomePage.IAPIClient
{
    public interface IRecruitmentClient
    {
        Task<DataResponsive<CareerApplicationResponse>> SubmitApplicationAsync(CareerApplicationRequest request, CancellationToken cancellationToken);
    }
}
