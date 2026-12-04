using Lib.Utils;
using Model.Admin;

namespace Service.Admin.IService
{
    public interface IContactService
    {
        Task<DataResponsive<ContactGetAll_ResponseData>> GetAllContact(ContactGetAll_RequestData requestData);
        Task<DataResponsive> UpdateContact(ContactUpdate_RequestData requestData);
    }
}
