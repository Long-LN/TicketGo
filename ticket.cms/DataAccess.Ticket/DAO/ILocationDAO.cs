using DataAccess.Ticket.DTO;
using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DAO
{
    public interface ILocationDAO
    {
        List<Country> Location_GetCountries(string logID);
        List<Province> Location_GetProvinces(int countryID, string logID);
        List<Ward> Location_GetWards(int provinceID, string logID);
    }
}
