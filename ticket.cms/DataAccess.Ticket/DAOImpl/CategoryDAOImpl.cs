using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using System.Collections.Generic;
using MySqlConnector;
using System.Threading.Tasks;

namespace DataAccess.Ticket.DAOImpl
{
    public class CategoryDAOImpl : ICategoryDAO
    {
        private readonly IMySQLHelper dbHelper;

        public CategoryDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            this.dbHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        }

        public async Task<List<CategoryDTO.Response>> GetListAsync()
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .Build();

            var categories = dbHelper.GetListSP<CategoryDTO.Response>("CMS_SP_Category_GetList", pars);
            return await Task.FromResult(categories ?? new List<CategoryDTO.Response>());
        }
    }
}
