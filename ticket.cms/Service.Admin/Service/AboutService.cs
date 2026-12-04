using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.Admin;
using Service.Admin.IService;

namespace Service.Admin.Service
{
    public class AboutService : IAboutService
    {
        private readonly IAboutDAO aboutDAO;

        public AboutService(IAboutDAO aboutDAO)
        {
            this.aboutDAO = aboutDAO;
        }

        public Task<DataResponsive<AboutGet_ResponseData>> GetAbout()
        {
            var responseData = new DataResponsive<AboutGet_ResponseData>();
            var returnData = new AboutGet_ResponseData();
            NLogLogger.LogInfo("GetAbout request");

            try
            {
                var daoRes = aboutDAO.GetAbout();
                if (daoRes.AboutInfo != null)
                {
                    returnData.AboutInfo = new AboutInfo
                    {
                        ContentID = daoRes.AboutInfo.ContentID,
                        ContentHTML = ContentSecurity.SanitizeHtml(daoRes.AboutInfo.ContentHTML),
                        UpdatedAt = daoRes.AboutInfo.UpdatedAt,
                        UpdatedBy = daoRes.AboutInfo.UpdatedBy
                    };
                    responseData.returnData(returnData, EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(returnData, EResponseCode.DATA_NOT_FOUND);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"GetAbout ResponseCode={responseData.ResponseCode}");
            return Task.FromResult(responseData);
        }

        public Task<DataResponsive> UpdateAbout(AboutUpdate_RequestData requestData)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo("UpdateAbout request");

            if (requestData == null || requestData.ContentHTML == null)
            {
                return Task.FromResult(responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
            }

            try
            {
                var daoRes = aboutDAO.UpdateAbout(new UpdateAboutRequest
                {
                    ContentHTML = ContentSecurity.SanitizeHtml(requestData.ContentHTML),
                    UpdatedBy = requestData.UpdatedBy
                });

                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"UpdateAbout ResponseCode={responseData.ResponseCode}");
            return Task.FromResult(responseData);
        }
    }
}
