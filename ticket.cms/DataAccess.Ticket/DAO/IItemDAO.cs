using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO
{
    public interface IItemDAO
    {
        GetItemListAllResponse GetItemListAll(GetItemListAllRequest requestData);
    }
}
