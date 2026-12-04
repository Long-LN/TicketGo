using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.Admin;
using Service.Admin.IService;

namespace Service.Admin.Service
{
    public class ContactService : IContactService
    {
        private readonly IContactDAO contactDAO;

        public ContactService(IContactDAO contactDAO)
        {
            this.contactDAO = contactDAO;
        }

        public Task<DataResponsive<ContactGetAll_ResponseData>> GetAllContact(ContactGetAll_RequestData requestData)
        {
            var responseData = new DataResponsive<ContactGetAll_ResponseData>();
            var returnData = new ContactGetAll_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var daoRes = contactDAO.GetAllContact(new GetAllContactRequest());

                returnData.Contacts = daoRes.Contacts.Select(MapInfo).ToList();
                returnData.TotalRecords = returnData.Contacts.Count;
                responseData.returnData(returnData, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return Task.FromResult(responseData);
        }

        public Task<DataResponsive> UpdateContact(ContactUpdate_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var daoRes = contactDAO.UpdateContact(new UpdateContactRequest
                {
                    ContactType = NormalizeContactType(requestData.ContactType),
                    Representative = NormalizeText(requestData.Representative),
                    Phone = NormalizeText(requestData.Phone),
                    Fax = NormalizeText(requestData.Fax),
                    Email = NormalizeText(requestData.Email),
                    Address = NormalizeText(requestData.Address),
                    LinkGMap = NormalizeText(requestData.LinkGMap),
                    UpdatedBy = NormalizeText(requestData.UpdatedBy)
                });

                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return Task.FromResult(responseData);
        }

        private static string NormalizeContactType(string? contactType)
        {
            return string.IsNullOrWhiteSpace(contactType)
                ? string.Empty
                : contactType.Trim().ToUpperInvariant();
        }

        private static string NormalizeText(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }

        private static ContactInfo MapInfo(ContactDto source)
        {
            return new ContactInfo
            {
                ContactID = source.ContactID,
                ContactType = source.ContactType,
                Representative = source.Representative,
                Phone = source.Phone,
                Fax = source.Fax,
                Email = source.Email,
                Address = source.Address,
                LinkGMap = source.LinkGMap,
                UpdatedAt = source.UpdatedAt,
                UpdatedBy = source.UpdatedBy
            };
        }
    }
}
