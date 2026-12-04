using APIClient.Ticket.Admin.Models.RequestData;
using Lib.Utils;

namespace APIClient.Ticket.Admin.IAPIClient;

public interface IContentMediaClient
{
    Task<DataResponsive> Register(ContentMediaRequestData request);
    Task<DataResponsive> Discard(ContentMediaRequestData request);
}
