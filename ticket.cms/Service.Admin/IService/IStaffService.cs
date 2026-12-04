using Lib.Utils;
using Model.Admin;

namespace Service.Admin.IService
{
    public interface IStaffService
    {
        Task<DataResponsive<StaffGetList_ResponseData>> GetListStaff(StaffGetList_RequestData requestData);
        Task<DataResponsive<StaffGetDetail_ResponseData>> GetDetailStaff(StaffGetDetail_RequestData requestData);
        Task<DataResponsive<StaffInsert_ResponseData>> InsertStaff(StaffInsert_RequestData requestData);
        Task<DataResponsive> UpdateStaff(StaffUpdate_RequestData requestData);
        Task<DataResponsive> DeleteStaff(StaffDelete_RequestData requestData);
    }
}
