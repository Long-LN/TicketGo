using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Newtonsoft.Json;

namespace Lib.Utils.Models
{
    public class ErrorException : ResponseData
    {
        public override string ToString()
        {
            return JsonConvert.SerializeObject(this);
        }
    }



}
