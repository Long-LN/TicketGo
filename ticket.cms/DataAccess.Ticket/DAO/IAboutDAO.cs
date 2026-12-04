using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO
{
    public interface IAboutDAO
    {
        GetAboutResponse GetAbout();
        BaseActionResponse UpdateAbout(UpdateAboutRequest requestData);
    }
}
