using System.Threading.Tasks;
using Lib.Utils;
using Model.Admin;

namespace Service.Admin.IService
{
    public interface IContactSubmissionService
    {
        Task<DataResponsive<ContactSubmissionGetList_ResponseData>> GetList(ContactSubmissionGetList_RequestData requestData);
        Task<DataResponsive<ContactSubmissionGetById_ResponseData>> GetById(long submissionId);
        Task<DataResponsive> UpdateStatus(long submissionId, ContactSubmissionUpdateStatus_RequestData requestData, string updatedBy);
        Task<DataResponsive> Delete(long submissionId, string deletedBy);
    }
}
