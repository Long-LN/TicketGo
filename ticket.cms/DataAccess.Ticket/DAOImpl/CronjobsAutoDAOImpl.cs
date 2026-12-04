using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using Lib.Utils.Attributes;
using MySqlConnector;

namespace DataAccess.Ticket.DAOImpl
{
    [LogParameter]
    public class CronjobsAutoDAOImpl : ICronjobsAutoDAO
    {
        private readonly IMySQLHelper dbHelper;

        public CronjobsAutoDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            this.dbHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        }

        public void UnlockExpired()
        {
            dbHelper.ExecuteNonQuerySP("SP_Order_UnlockExpired");
        }

        public void SyncDWH()
        {
            dbHelper.ExecuteNonQuerySP("priv_SP_ETL_Master_RunAll");
        }

        public BaseActionResponse CMSStatusAutoUpdate()
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Schedule_AutoUpdateStatus", pars);

            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

            return response;
        }

        public BaseActionResponse AutoRefund()
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            // Nếu SP này có trả về List thì dev có thể đổi BaseActionResponse 
            // thành 1 Response model phù hợp và xài GetListSP<T>
            dbHelper.ExecuteNonQuerySP("SP_Order_AutoRefundBySchedule", pars);

            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

            return response;
        }
    }
}
