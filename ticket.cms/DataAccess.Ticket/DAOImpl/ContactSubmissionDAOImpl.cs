using System.Collections.Generic;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using MySqlConnector;
using MySQLHelpers;

namespace DataAccess.Ticket.DAOImpl
{
    public class ContactSubmissionDAOImpl : IContactSubmissionDAO
    {
        private readonly IMySQLHelper dbHelper;

        public ContactSubmissionDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            dbHelper = dBHelperFactory.GetOrAddDBHelper(
                "Ticket",
                ConnectionString.ResolveLocal("Ticket"));
        }

        public ContactSubmissionGetListResponse GetList(ContactSubmissionGetListRequest requestData)
        {
            var response = new ContactSubmissionGetListResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Keyword", requestData.Keyword)
                .AddInput("p_FormType", requestData.FormType)
                .AddInput("p_Status", requestData.Status)
                .AddInput("p_FromDate", requestData.FromDate)
                .AddInput("p_ToDate", requestData.ToDate)
                .AddInput("p_PageIndex", requestData.PageIndex)
                .AddInput("p_PageSize", requestData.PageSize)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_TotalPages", MySqlDbType.Int32)
                .AddOutput("p_TotalPending", MySqlDbType.Int32)
                .AddOutput("p_TotalContacted", MySqlDbType.Int32)
                .Build();

            var list = dbHelper.GetListSP<ContactSubmissionDto>("CMS_SP_ContactSubmission_GetList", pars);
            if (list != null)
            {
                response.Submissions = list;
            }
            else
            {
                response.Submissions = new List<ContactSubmissionDto>();
            }
            
            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.TotalPages = pars.GetValue<int>("p_TotalPages");
            response.TotalPending = pars.GetValue<int>("p_TotalPending");
            response.TotalContacted = pars.GetValue<int>("p_TotalContacted");
            
            response.ResponseCode = 1;
            return response;
        }

        public ContactSubmissionGetByIdResponse GetById(long submissionId)
        {
            var response = new ContactSubmissionGetByIdResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_SubmissionId", submissionId)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var data = dbHelper.GetInstanceSP<ContactSubmissionDto>("CMS_SP_ContactSubmission_GetById", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            
            if (data != null)
            {
                response.Data = data;
            }
            
            return response;
        }

        public BaseActionResponse UpdateStatus(ContactSubmissionUpdateStatusRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_SubmissionId", requestData.SubmissionId)
                .AddInput("p_Status", requestData.Status)
                .AddInput("p_AdminNote", requestData.AdminNote)
                .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_ContactSubmission_UpdateStatus", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public BaseActionResponse Delete(ContactSubmissionDeleteRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_SubmissionId", requestData.SubmissionId)
                .AddInput("p_DeletedBy", requestData.DeletedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_ContactSubmission_Delete", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }
    }
}
