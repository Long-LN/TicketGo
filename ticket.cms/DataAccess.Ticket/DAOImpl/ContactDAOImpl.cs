using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using MySqlConnector;
using Microsoft.Extensions.Configuration;

namespace DataAccess.Ticket.DAOImpl
{
    public class ContactDAOImpl : IContactDAO
    {
        private readonly IMySQLHelper dbHelper;

        public ContactDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            dbHelper = dBHelperFactory.GetOrAddDBHelper(
                "Ticket",
                ConnectionString.ResolveLocal("Ticket"));
        }

        public GetAllContactResponse GetAllContact(GetAllContactRequest requestData)
        {
            var response = new GetAllContactResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters().Build();

            response.Contacts = dbHelper.GetListSP<ContactDto>("CMS_SP_Contact_GetAll", pars) ?? new List<ContactDto>();
            response.ResponseCode = 1;
            response.ResponseMessage = string.Empty;
            return response;
        }

        public BaseActionResponse UpdateContact(UpdateContactRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ContactType", requestData.ContactType)
                .AddInput("p_Representative", requestData.Representative)
                .AddInput("p_Phone", requestData.Phone)
                .AddInput("p_Fax", requestData.Fax)
                .AddInput("p_Email", requestData.Email)
                .AddInput("p_Address", requestData.Address)
                .AddInput("p_LinkGMap", requestData.LinkGMap)
                .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Contact_Update", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public HomePageContactDto GetContact()
        {
            var result = Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") == true
                ? dbHelper.GetInstanceSP<HomePageContactDto>("SP_Contact_Get", MySqlParameterExtention.CreateMySqlParameters().AddInput("p_ContactType", "CUSTOMER").Build())
                : dbHelper.GetInstanceSP<HomePageContactDto>("SP_Contact_Get");
            if (result == null)
            {
                result = new HomePageContactDto();
            }
            return result;
        }
    }
}
