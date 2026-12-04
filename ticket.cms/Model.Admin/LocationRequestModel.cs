using Lib.Utils.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Model.Admin
{
    public class Location_GetProvince_RequestData : RequestData
    {
        public int CountryID { get; set; }
    }

    public class Location_GetWard_RequestData : RequestData
    {
        public int ProvinceID { get; set; }
    }
}
