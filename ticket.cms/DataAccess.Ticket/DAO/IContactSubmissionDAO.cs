using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO
{
    public interface IContactSubmissionDAO
    {
        ContactSubmissionGetListResponse GetList(ContactSubmissionGetListRequest requestData);
        ContactSubmissionGetByIdResponse GetById(long submissionId);
        BaseActionResponse UpdateStatus(ContactSubmissionUpdateStatusRequest requestData);
        BaseActionResponse Delete(ContactSubmissionDeleteRequest requestData);
    }
}
