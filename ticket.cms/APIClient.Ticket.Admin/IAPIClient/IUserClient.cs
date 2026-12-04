using APIClient.Ticket.Admin.Models.RequestData;
using APIClient.Ticket.Admin.Models.ResponseData;
using Lib.Utils;

namespace APIClient.Ticket.Admin.IAPIClient
{
 public interface IUserClient
 {
 Task<ClientResponse.TicketAPIsAdmin.UserGetList> GetListUser(ClientRequest.TicketAPIsAdmin.UserGetList requestData);
 Task<ClientResponse.TicketAPIsAdmin.UserGetById> GetUserById(ClientRequest.TicketAPIsAdmin.UserGetById requestData);
 Task<DataResponsive<ClientResponse.TicketAPIsAdmin.UserInsert>> InsertUser(ClientRequest.TicketAPIsAdmin.UserInsert requestData);
 Task<DataResponsive> UpdateUser(ClientRequest.TicketAPIsAdmin.UserUpdate requestData);
 Task<DataResponsive> ChangeUserStatus(ClientRequest.TicketAPIsAdmin.UserChangeStatus requestData);
 Task<DataResponsive> DeleteUser(ClientRequest.TicketAPIsAdmin.UserDelete requestData);
 Task<DataResponsive> ResetUserPassword(ClientRequest.TicketAPIsAdmin.UserResetPassword requestData);
 Task<ClientResponse.TicketAPIsAdmin.UserGetOrderHistory> GetUserOrderHistory(ClientRequest.TicketAPIsAdmin.UserGetOrderHistory requestData);
 Task<DataResponsive> BatchUpdateUserLimit(ClientRequest.TicketAPIsAdmin.UserBatchUpdateLimit requestData);
 }
}
