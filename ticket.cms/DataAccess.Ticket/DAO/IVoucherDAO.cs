using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO
{
    public interface IVoucherDAO
    {
        BaseActionResponse ChangeStatus(VoucherChangeStatusRequest requestData);
        BaseActionResponse Delete(VoucherDeleteRequest requestData);
        VoucherGetByIdResponse GetById(long voucherId);
        VoucherGetListResponse GetList(VoucherGetListRequest requestData);
        VoucherGetUsageHistoryResponse GetUsageHistory(VoucherGetUsageHistoryRequest requestData);
        BaseActionResponse Save(VoucherSaveRequest requestData, out long newVoucherId);
        BaseActionResponse ToggleVisible(VoucherToggleVisibleRequest requestData);
        VoucherGetAudienceMembersResponse GetAudienceMembers(VoucherGetAudienceMembersRequest requestData);
    }
}
