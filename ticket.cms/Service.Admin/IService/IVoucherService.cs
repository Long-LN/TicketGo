using System.Threading.Tasks;
using Lib.Utils;
using Model.Admin;

namespace Service.Admin.IService
{
    public interface IVoucherService
    {
        Task<DataResponsive<VoucherGetListResponseModel>> GetList(VoucherGetListRequestModel requestData);
        Task<DataResponsive<VoucherGetByIdResponseModel>> GetById(long voucherId);
        Task<DataResponsive<VoucherGetUsageHistoryResponseModel>> GetUsageHistory(VoucherGetUsageHistoryRequestModel requestData);
        Task<DataResponsive> ChangeStatus(VoucherChangeStatusRequestModel requestData, string updatedBy);
        Task<DataResponsive> Delete(VoucherDeleteRequestModel requestData, string deletedBy);
        Task<DataResponsive> Save(VoucherSaveRequestModel requestData, string userAction);
        Task<DataResponsive> ToggleVisible(VoucherToggleVisibleRequestModel requestData, string updatedBy);
        Task<DataResponsive<VoucherGetAudienceMembersResponseModel>> GetAudienceMembers(VoucherGetAudienceMembersRequestModel requestData);
    }
}
