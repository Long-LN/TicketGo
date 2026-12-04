using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Model.Admin;
using Service.Admin.IService;
using System;
using System.Threading.Tasks;

namespace Service.Admin.Service
{
    public class ItemService : IItemService
    {
        private readonly IItemDAO itemDAO;

        public ItemService(IItemDAO itemDAO)
        {
            this.itemDAO = itemDAO;
        }

        public async Task<DataResponsive<ItemGetListAll_ResponseData>> GetItemListAll(ItemGetListAll_RequestData requestData)
        {
            var responseData = new DataResponsive<ItemGetListAll_ResponseData>();
            try
            {
                var daoReq = new GetItemListAllRequest { Keyword = requestData.Keyword, ItemType = requestData.ItemType };
                var daoRes = itemDAO.GetItemListAll(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    var returnData = new ItemGetListAll_ResponseData { Items = daoRes.Items, TotalRecords = daoRes.TotalRecords };
                    responseData.returnData(returnData, EResponseCode.SUCCESS, daoRes.ResponseMessage);
                }
                else responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }
    }
}
