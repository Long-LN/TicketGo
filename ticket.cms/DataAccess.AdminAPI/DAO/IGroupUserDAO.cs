using DataAccess.AdminAPI.DTO;

namespace DataAccess.AdminAPI.DAO
{
    public interface IGroupUserDAO
    {
        int Delete(int groupID);
        List<GroupUser> GetList(string keyword, int pageSize, int pageIndex);
        int Save(GroupUser group);
    }
}
