using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DTO
{
    public class Country
    {
        public int CountryID { get; set; }
        public string CountryCode { get; set; }
        public string CountryName { get; set; }
    }

    public class Province
    {
        public int ProvinceID { get; set; }
        public string ProvinceCode { get; set; }
        public string ProvinceName { get; set; }
        public string Type { get; set; }
    }

    public class Ward
    {
        public int WardID { get; set; }
        public string WardCode { get; set; }
        public string WardName { get; set; }
        public string Type { get; set; }
    }
}
