using Lib.Utils;
using Model.Admin;

namespace Service.Admin.IService
{
    public interface IAboutService
    {
        Task<DataResponsive<AboutGet_ResponseData>> GetAbout();
        Task<DataResponsive> UpdateAbout(AboutUpdate_RequestData requestData);
    }
}
