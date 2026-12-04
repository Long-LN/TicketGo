using DataAccess.AdminAPI.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccess.AdminAPI.DAO
{
    public interface IErrorLogDAO
    {
        List<ErrorLog> GetErrorLog(DateTime fromDate, DateTime toDate, int page = 1, int pageSize = 100000);
        int Delete(DateTime fromDate, DateTime toDate);
    }
}
