using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Model.CDN
{
    public class S3BucketPolicy
    {
        public string Version { get; set; }

        public List<Statement> Statement { get; set; }
    }

    public class Statement
    {
        public string Effect { get; set; }

        public Principal Principal { get; set; }

        public List<string> Action { get; set; }

        public List<string> Resource { get; set; }
    }

    public class Principal
    {
        public List<string> AWS { get; set; }
    }

}
