using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Model.CDN
{
    public class GenerateImageQRByVietQRRequestData
    {
        /// <summary>
        /// 
        /// </summary>
        /// <example>970432</example>
        public string BinCode { get; set; } = null!;
        /// <summary>
        /// 
        /// </summary>
        /// <example>113366668888</example>
        public string AccountNumber { get; set; } = null!;
        /// <summary>
        /// 
        /// </summary>
        /// <example>UNG_HO_QUY_VAC_XIN_COVID_19</example>
        public string AccountName { get; set; } = null!;
    }
}
