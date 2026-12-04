using System;
using System.Collections.Generic;
using System.Text;

namespace Lib.Utils.Models
{
    public class ResponseDataBadRequest : ResponseData
    {
        public dynamic Detail { get; set; }
    }
}
