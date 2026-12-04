using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Lib.Utils.Extentions;
using Newtonsoft.Json;

namespace Lib.Utils
{
    public class Telco
    {
        /// <summary>
        /// Mã code nhà mạng
        /// </summary>
        public string Code { get; set; }

        /// <summary>
        /// Tên nhà mạng
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public string Prefix { get; set; }

        /// <summary>
        /// Lấy ra danh sách telco
        /// </summary>
        /// <returns></returns>
        public static List<Telco> GetList()
        {
            var json = @"[{'Code':'VTEL','Name':'Viettel','Prefix':'096,097,098,0162,0163,0164,0165,0166,0167,0168,0169,086,032,033,034,035,036,037,038,039'},{'Code':'GPC','Name':'VinaPhone','Prefix':'091,094,0123,0124,0125,0127,0129,088,081,082,083,084,085'},{'Code':'VMS','Name':'Mobifone','Prefix':'090,093,0120,0121,0122,0126,0128,089,070,076,077,078,079'},{'Code':'SFONE','Name':'SFone','Prefix':'095'},{'Code':'VNM','Name':'VietNamMobile','Prefix':'092,0188,0186,056,058,052'},{'Code':'GTEL','Name':'Gmobile','Prefix':'099,0199,059'},{'Code':'WINTEL','Name':'Wintel','Prefix':'055'}]";
            var telcos = json.StringToObject<IList<Telco>>();
            var list = (from telco in telcos
                        let arr = telco.Prefix.Split(',')
                        from s in arr
                        select new Telco { Code = telco.Code, Name = telco.Name, Prefix = s }).ToList();

            return list;
        }

        /// <summary>
        /// Lấy ra telco từ prefix
        /// </summary>
        /// <param name="prefix"></param>
        /// <returns></returns>
        public static Telco Get(string prefix)
        {
            return GetList().Find(t => t.Prefix == prefix);
        }

        /// <summary>
        /// Kiểm tra số điện thoại hợp lệ
        /// </summary>
        /// <param name="phoneNumber"></param>
        /// <returns>
        /// true: Hợp lệ
        /// false: Không hợp lệ
        /// </returns>
        public static bool IsPhoneNumber(string phoneNumber)
        {
            try
            {
                var prefix = string.Empty;
                if (string.IsNullOrEmpty(phoneNumber) || phoneNumber.Length < 10 || phoneNumber.Length > 11)
                    return false;

                if (!Config.IsNumber(phoneNumber))
                    return false;

                prefix = phoneNumber.Substring(0, phoneNumber.Length - 7);

                var listTel = GetList();
                return GetList().Exists(t => t.Prefix == prefix);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return false;
            }
        }
    }
}
