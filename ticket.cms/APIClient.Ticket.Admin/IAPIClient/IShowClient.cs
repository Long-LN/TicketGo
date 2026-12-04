using APIClient.Ticket.Admin.Models;
using Lib.Utils;
using Lib.Utils.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace APIClient.Ticket.Admin.IAPIClient
{
    public interface IShowClient
    {
        /// <summary>
        /// Lấy danh sách show kèm kết quả ứng dụng, coi phản hồi thành công thiếu danh sách là lỗi.
        /// </summary>
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ShowGetList>> GetListShowResult(ClientRequest.TicketAPIsAdmin.ShowGetList requestData);
        /// <summary>
        /// Lấy chi tiết show kèm kết quả ứng dụng, coi phản hồi thành công thiếu thông tin show là lỗi.
        /// </summary>
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ShowGetDetail>> GetDetailShowResult(ClientRequest.TicketAPIsAdmin.ShowGetDetail requestData);
        /// <summary>
        /// Lấy các loại hình show kèm kết quả ứng dụng, coi phản hồi thành công thiếu dữ liệu là lỗi.
        /// </summary>
        Task<DataResponsive<List<ClientResponse.TicketAPIsAdmin.CategoryDto>>> GetCategoryListResult();
        Task<DataResponsive> AssignCategories(ClientRequest.TicketAPIsAdmin.ShowCategoryAction requestData);
        Task<DataResponsive> ChangeStatus(ClientRequest.TicketAPIsAdmin.ShowChangeStatus requestData);
        Task<DataResponsive> DeleteShow(ClientRequest.TicketAPIsAdmin.ShowDelete requestData);
        Task<ClientResponse.TicketAPIsAdmin.ShowGetDetail> GetDetailShow(ClientRequest.TicketAPIsAdmin.ShowGetDetail requestData);
        Task<ClientResponse.TicketAPIsAdmin.ShowGetList> GetListShow(ClientRequest.TicketAPIsAdmin.ShowGetList requestData);
        Task<List<ClientResponse.TicketAPIsAdmin.ShowGenaralInfo>> GetListShowActive();
        Task<List<ClientResponse.TicketAPIsAdmin.ShowGenaralInfo>> GetListShowAvailable();
        Task<ClientResponse.TicketAPIsAdmin.ShowGetCategories> GetShowCategories(ClientRequest.TicketAPIsAdmin.ShowGetCategories requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ShowInsert>> InsertShow(ClientRequest.TicketAPIsAdmin.ShowInsert requestData);
        Task<DataResponsive> RemoveCategories(ClientRequest.TicketAPIsAdmin.ShowCategoryAction requestData);
        Task<DataResponsive> ReplaceCategories(ClientRequest.TicketAPIsAdmin.ShowCategoryAction requestData);
        Task<DataResponsive> UpdateShow(ClientRequest.TicketAPIsAdmin.ShowUpdate requestData);
    }
}
