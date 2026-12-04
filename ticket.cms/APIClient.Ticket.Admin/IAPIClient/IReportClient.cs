using APIClient.Ticket.Admin.Models;
using Lib.Utils;
using System.Threading.Tasks;
using Request = APIClient.Ticket.Admin.Models.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin;

namespace APIClient.Ticket.Admin.IAPIClient
{
    public interface IReportClient
    {
        Task<DataResponsive<Response.ReportSalesSummary_ResponseData>> GetSalesSummary(Request.ReportSalesSummary requestData);
        Task<DataResponsive<Response.ReportSalesDetail_ResponseData>> GetSalesDetail(Request.ReportSalesDetail requestData);
        Task<DataResponsive<Response.ReportCancelDetail_ResponseData>> GetCancelDetail(Request.ReportCancelDetail requestData);
    }
}
