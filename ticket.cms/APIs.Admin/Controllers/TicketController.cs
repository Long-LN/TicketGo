using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Service.Admin.IService;

namespace APIs.Admin.Controllers
{
    [Route("v{version:apiVersion}/[action]")]
    [ApiVersion("1.0")]
    [ValidateModel]
    [ApiController]
    public class TicketController : ControllerBase
    {
        private readonly ITicketService ticketService;

        public TicketController(ITicketService ticketService)
        {
            this.ticketService = ticketService;
        }

        [HttpPost]
        public Task<DataResponsive> RevokeTicketLocal([FromBody] TicketRevokeLocal_RequestData requestData)
        {
            return ticketService.RevokeTicketLocal(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<TicketShowDropdown_ResponseData>> GetTicketShowDropdown([FromBody] TicketShowDropdown_RequestData requestData)
        {
            return ticketService.GetTicketShowDropdown(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<TicketScheduleDropdown_ResponseData>> GetTicketScheduleDropdown([FromBody] TicketScheduleDropdown_RequestData requestData)
        {
            return ticketService.GetTicketScheduleDropdown(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<TicketStatusOptions_ResponseData>> GetTicketStatusOptions([FromBody] TicketStatusOptions_RequestData requestData)
        {
            return ticketService.GetTicketStatusOptions(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<TicketGetList_ResponseData>> GetListTicket([FromBody] TicketGetList_RequestData requestData)
        {
            return ticketService.GetTicketList(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<TicketGetDetail_ResponseData>> GetDetailTicket([FromBody] TicketGetDetail_RequestData requestData)
        {
            return ticketService.GetTicketDetail(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<TicketCancel_ResponseData>> CancelTicket([FromBody] TicketCancel_RequestData requestData)
        {
            return ticketService.CancelTicket(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<TicketRefundFailed_ResponseData>> RefundFailedTicket([FromBody] TicketRefundFailed_RequestData requestData)
        {
            return ticketService.RefundFailedTicket(requestData);
        }
    }
}
