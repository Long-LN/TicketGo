using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;

namespace Lib.Utils.Models
{
    public class ErrorForbiden : ResponseData
    {
        public override string ToString()
        {
            return JsonConvert.SerializeObject(this);
        }
    }
}
