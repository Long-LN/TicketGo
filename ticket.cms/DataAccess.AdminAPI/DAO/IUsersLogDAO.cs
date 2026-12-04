using DataAccess.AdminAPI.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccess.AdminAPI.DAO
{
    public interface IUsersLogDAO
    {
        List<UsersLog> GetListUsersLog(DateTime fromDate, DateTime toDate, int userID, int functionID);
        int DeleteUsersLog(DateTime fromDate, DateTime toDate, int userID, int functionID);
        int InsertUsersLog(UsersLog log);
    }
}
