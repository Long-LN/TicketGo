using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using MySqlConnector;

namespace DataAccess.Ticket.DAOImpl
{
    public class AboutDAOImpl : IAboutDAO
    {
        private readonly IMySQLHelper dbHelper;

        public AboutDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            dbHelper = dBHelperFactory.GetOrAddDBHelper(
                "Ticket",
                ConnectionString.ResolveLocal("Ticket"));
        }

        public GetAboutResponse GetAbout()
        {
            var response = new GetAboutResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters().Build();

            response.AboutInfo = dbHelper.GetInstanceSP<AboutDto>("CMS_SP_About_Get", pars);
            response.ResponseCode = 1;
            response.ResponseMessage = string.Empty;
            return response;
        }

        public BaseActionResponse UpdateAbout(UpdateAboutRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ContentHTML", requestData.ContentHTML)
                .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_About_Update", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }
    }
}
