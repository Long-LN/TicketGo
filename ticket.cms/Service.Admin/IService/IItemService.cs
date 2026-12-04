using Lib.Utils;
using Model.Admin;
using System.Threading.Tasks;

namespace Service.Admin.IService
{
    public interface IItemService
    {
        Task<DataResponsive<ItemGetListAll_ResponseData>> GetItemListAll(ItemGetListAll_RequestData requestData);
    }
}
