using Lib.Utils;
using Model.HomePage;

namespace Service.HomePage.IService;

public interface IRecruitmentService
{
    Task<DataResponsive<CareerApplicationResponseData>> SubmitApplicationAsync(CareerApplicationRequestData request, string? ipAddress, CancellationToken cancellationToken);
}
