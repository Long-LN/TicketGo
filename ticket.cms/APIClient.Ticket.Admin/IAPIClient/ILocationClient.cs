using System;
using System.Collections.Generic;
using System.Text;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace APIClient.Ticket.Admin.IAPIClient
{
    public interface ILocationClient
    {
        Task<Response.LocationGetCountry> Location_GetCountries();
        Task<Response.LocationGetProvince> Location_GetProvinces(Request.LocationGetProvince requestData);
        Task<Response.LocationGetWard> Location_GetWards(Request.LocationGetWard requestData);
    }
}
