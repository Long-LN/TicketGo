using APIClient.Ticket.CDN.Models;
using Lib.Utils;
using Lib.Utils.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace APIClient.Ticket.CDN.IAPIClient
{
    public interface IMediaClient
    {
        Task<IEnumerable<DataResponsive>> DeleteMultiObject(ClientRequest.TicketAPIsCDN.DeleteMultiObjectByFullPathRequestData requestData);
        Task<DataResponsive> DeleteObject(ClientRequest.TicketAPIsCDN.DeleteObjectByFullPathRequestData requestData);
        Task<DataResponsive> UploadImage(ClientRequest.TicketAPIsCDN.UploadImageRequestData requestData);
        Task<IEnumerable<DataResponsive>> UploadMultiImage(ClientRequest.TicketAPIsCDN.UploadMultiImageRequestData requestData);
        Task<DataResponsive> UploadPdf(ClientRequest.TicketAPIsCDN.UploadPdfRequestData requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsCDN.ObjectPagedListResponseData>> GetListObject(ClientRequest.TicketAPIsCDN.GetListObjectRequestData requestData);
    }
}
