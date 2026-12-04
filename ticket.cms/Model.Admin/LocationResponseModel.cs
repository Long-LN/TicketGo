using DataAccess.Ticket.DTO;
using System;
using System.Collections.Generic;
using System.Text;

namespace Model.Admin
{
    public class Location_GetCountry_ResponseData
    {
        public List<Country> Countries { get; set; } = new List<Country>();
    }

    public class Location_GetProvince_ResponseData
    {
        public List<Province> Provinces { get; set; } = new List<Province>();
    }

    public class Location_GetWard_ResponseData
    {
        public List<Ward> Wards { get; set; } = new List<Ward>();
    }
}
