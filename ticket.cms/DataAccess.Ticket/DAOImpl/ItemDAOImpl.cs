using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using Lib.Utils.Attributes;
using MySqlConnector;

namespace DataAccess.Ticket.DAOImpl
{
    [LogParameter]
    public class ItemDAOImpl : IItemDAO
    {
        private readonly IMySQLHelper dbHelper;

        public ItemDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            this.dbHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        }

        public GetItemListAllResponse GetItemListAll(GetItemListAllRequest requestData)
        {
            var response = new GetItemListAllResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Keyword", requestData.Keyword)
                .AddInput("p_ItemType", requestData.ItemType)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .Build();

            response.Items = dbHelper.GetListSP<ItemDto>("SP_Item_GetListALL", pars);
            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = 1;
            response.ResponseMessage = "Success";
            return response;
        }
    }
}
