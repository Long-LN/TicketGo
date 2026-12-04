using Lib.Utils;
using APIClient.Ticket.Admin.Models;
namespace APIClient.Ticket.Admin.IAPIClient;
public interface IVenueClient
{
    Task<DataResponsive<VenueListResponse>> GetList(VenueListRequest request);
    Task<DataResponsive<VenueDetailResponse>> GetById(VenueIdRequest request);
    Task<DataResponsive<List<VenueDropdownItem>>> GetDropdown();
    Task<DataResponsive<VenueSaveResponse>> Save(VenueSaveRequest request);
    Task<DataResponsive> Delete(VenueIdRequest request);
}
