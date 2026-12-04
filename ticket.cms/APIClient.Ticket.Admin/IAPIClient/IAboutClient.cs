using APIClient.Ticket.Admin.Models.RequestData;
using APIClient.Ticket.Admin.Models.ResponseData;
using Lib.Utils;

namespace APIClient.Ticket.Admin.IAPIClient
{
    public interface IAboutClient
    {
        Task<ClientResponse.TicketAPIsAdmin.AboutGet?> GetAbout();
        Task<DataResponsive> UpdateAbout(ClientRequest.TicketAPIsAdmin.AboutUpdate requestData);
    }
}
