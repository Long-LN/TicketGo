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
        Task<DataResponsive> UploadCareerCvAsync(Microsoft.AspNetCore.Http.IFormFile file, CancellationToken cancellationToken);
        Task<IEnumerable<DataResponsive>> DeleteMultiObject(ClientRequest.CircusAPIsCDN.DeleteMultiObjectByFullPathRequestData requestData);
        Task<DataResponsive> DeleteObject(ClientRequest.CircusAPIsCDN.DeleteObjectByFullPathRequestData requestData);
        Task<DataResponsive> UploadImage(ClientRequest.CircusAPIsCDN.UploadImageRequestData requestData);
        Task<IEnumerable<DataResponsive>> UploadMultiImage(ClientRequest.CircusAPIsCDN.UploadMultiImageRequestData requestData);
        Task<DataResponsive> UploadPdf(ClientRequest.CircusAPIsCDN.UploadPdfRequestData requestData);
    }
}
