using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO
{
    public interface ISponsorDAO
    {
        GetSponsorListResponse GetSponsorList(GetSponsorListRequest requestData);
        GetSponsorByIdResponse GetSponsorById(GetSponsorByIdRequest requestData);
        InsertSponsorResponse InsertSponsor(InsertSponsorRequest requestData);
        BaseActionResponse UpdateSponsor(UpdateSponsorRequest requestData);
        BaseActionResponse DeleteSponsor(DeleteSponsorRequest requestData);
    }
}
