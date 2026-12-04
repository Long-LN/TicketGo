using DataAccess.Ticket.DAO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.Admin;
using Service.Admin.IService;
using System;
using System.Collections.Generic;
using System.Text;

namespace Service.Admin.Service
{
    public class LocationService : ILocationService
    {
        private readonly ILocationDAO locationDAO;

        public LocationService(ILocationDAO locationDAO)
        {
            this.locationDAO = locationDAO;
        }

        public async Task<DataResponsive<Location_GetCountry_ResponseData>> Location_GetCountries()
        {
            var responseData = new DataResponsive<Location_GetCountry_ResponseData>();
            var returnData = new Location_GetCountry_ResponseData();
            try
            {
                var logID = DateTime.Now.Ticks.ToString();
                var daoRes = locationDAO.Location_GetCountries(logID);
                if (daoRes != null)
                {
                    returnData.Countries = daoRes;
                    responseData.returnData(returnData, EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL);
                }

                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive<Location_GetProvince_ResponseData>> Location_GetProvinces(Location_GetProvince_RequestData requestData)
        {
            var responseData = new DataResponsive<Location_GetProvince_ResponseData>();
            var returnData = new Location_GetProvince_ResponseData();
            try
            {
                var totalRecords = 0;
                var daoRes = locationDAO.Location_GetProvinces(requestData.CountryID, requestData.RequestID);
                if (totalRecords >= 0)
                {
                    returnData.Provinces = daoRes;
                    responseData.returnData(returnData, EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL);
                }

                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive<Location_GetWard_ResponseData>> Location_GetWards(Location_GetWard_RequestData requestData)
        {
            var responseData = new DataResponsive<Location_GetWard_ResponseData>();
            var returnData = new Location_GetWard_ResponseData();
            try
            {
                var totalRecords = 0;
                var daoRes = locationDAO.Location_GetWards(requestData.ProvinceID, requestData.RequestID);
                if (totalRecords >= 0)
                {
                    returnData.Wards = daoRes;
                    responseData.returnData(returnData, EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL);
                }

                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }
    }
}
