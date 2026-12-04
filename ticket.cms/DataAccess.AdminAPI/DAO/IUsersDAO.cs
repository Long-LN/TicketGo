using DataAccess.AdminAPI.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccess.AdminAPI.DAO
{
    public interface IUsersDAO
    {
        int Authentication(string username, string password);
        Users SelectByUserID(int userID);
        Users GetByUsername(string username);
        List<Users> GetListUsers(string keyword, int isActive, int isGrant);
        List<Users> GetAllUserByStatus(int status);
        int UpdateUsers(Users users);
        int DelleteUsers(int userID);
        int UpdateActiveUser(int userID);
        int ChangePassword(string userName, string passwordOld, string passwordNew);
        int UpdateUserLock(int userID, bool isLock);
    }
}
