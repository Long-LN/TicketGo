using DataAccess.AdminAPI.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccess.AdminAPI.DAO
{
    public interface IFunctionsDAO
    {
        Functions GetFunctionByFunctionID(int functionID);
        Functions GetFunctionByActionName(string actionName);
        List<Functions> GetListFunctionByUserID(int userID, int grant);
        int InsertUpdateFunction(Functions functions);
        int UpdateOrder(int functionID, int parentID, int order);
        int DelleteFunction(int functionID);
        List<Functions> SelectAllFunctionID(int fatherID, string name, int isactive, int isdisplay);
    }
}
