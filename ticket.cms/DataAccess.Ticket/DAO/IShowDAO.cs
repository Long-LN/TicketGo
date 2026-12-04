using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAOImpl
{
    public interface IShowDAO
    {
        BaseActionResponse AssignCategories(ShowCategoryRequest requestData);
        BaseActionResponse ChangeStatus(ChangeShowStatusRequest requestData);
        BaseActionResponse DeleteShow(DeleteShowRequest requestData);
        GetShowByIdResponse GetShowById(GetShowByIdRequest requestData);
        GetShowCategoriesResponse GetShowCategories(GetShowCategoriesRequest requestData);
        GetShowListResponse GetShowList(GetShowListRequest requestData);
        InsertShowResponse InsertShow(InsertShowRequest requestData);
        BaseActionResponse RemoveCategories(ShowCategoryRequest requestData);
        BaseActionResponse ReplaceCategories(ShowCategoryRequest requestData);
        BaseActionResponse UpdateShow(UpdateShowRequest requestData);
    }
}