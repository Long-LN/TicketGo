using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using Lib.Utils.Enum;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace DataAccess.Ticket.DAOImpl
{
    public class LocationDAOImpl : ILocationDAO
    {
        private readonly IMySQLHelper dbHelper;

        public LocationDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            this.dbHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        }

        public List<Country> Location_GetCountries(string logID)
        {
            try
            {
                var result = dbHelper.GetListSP<Country>("SP_Location_GetCountries");
                return result;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                return null;
            }
        }

        public List<Province> Location_GetProvinces(int countryID, string logID)
        {
            try
            {
                var pars = new MySqlParameter[1];
                pars[0] = new MySqlParameter("p_CountryID", countryID);
                var result = dbHelper.GetListSP<Province>("SP_Location_GetProvinces", pars);
                return result;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                return null;
            }
        }

        public List<Ward> Location_GetWards(int provinceID, string logID)
        {
            try
            {
                var pars = new MySqlParameter[1];
                pars[0] = new MySqlParameter("p_ProvinceID", provinceID);
                var result = dbHelper.GetListSP<Ward>("SP_Location_GetWards", pars);
                return result;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                return null;
            }
        }
    }
}
