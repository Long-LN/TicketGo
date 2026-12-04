using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.Ticket.Admin.Models.ResponseData
{
    public partial class ClientResponse
    {
        public partial class TicketAPIsAdmin
        {
            public class LocationGetCountry
            {
                public List<CountryDto> Countries { get; set; } = new List<CountryDto>();
            }

            public class LocationGetProvince
            {
                public List<ProvinceDto> Provinces { get; set; } = new List<ProvinceDto>();
            }


            public class LocationGetWard
            {
                public List<WardDto> Wards { get; set; } = new List<WardDto>();
            }

            public class CountryDto
            {
                public int CountryID { get; set; }
                public string CountryCode { get; set; }
                public string CountryName { get; set; }
            }

            public class ProvinceDto
            {
                public int ProvinceID { get; set; }
                public string ProvinceCode { get; set; }
                public string ProvinceName { get; set; }
                public string Type { get; set; }
            }

            public class WardDto
            {
                public int WardID { get; set; }
                public string WardCode { get; set; }
                public string WardName { get; set; }
                public string Type { get; set; }
            }
        }
    }
}
