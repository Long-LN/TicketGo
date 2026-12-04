using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO
{
    public interface IContactDAO
    {
        GetAllContactResponse GetAllContact(GetAllContactRequest requestData);
        HomePageContactDto GetContact();
        BaseActionResponse UpdateContact(UpdateContactRequest requestData);
    }
}
