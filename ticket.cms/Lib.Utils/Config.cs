using Lib.Utils.Models;
using Lib.Utils.Utility;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Lib.Utils
{
    public static class Config
    {
        public static IConfiguration configuration { get; set; }
        public static IHttpContextFactory httpContextFactory { get; set; }
        public static string UrlRoot { get { return configuration.GetSection("UrlConfig:UrlRoot").Value; } }

        public static string Domain { get { return GetAppsetting("DOMAIN"); } }
        /// <summary>
        /// Lấy pathbase
        /// </summary>
        /// <returns></returns>
        public static string GetPathBase()
        {
            try
            {
                return configuration.GetSection($"PathBase").Value ?? "";
            }
            catch (Exception)
            {
                NLogLogger.Info("PathBase key not found");
                return "";
            }
        }

        /// <summary>
        /// Lấy config theo cụm AppSettings thay thế cho tất cả các key appSetting từ MVC cũ
        /// </summary>
        /// <param name="subKey"></param>
        /// <returns></returns>
        public static string GetAppsetting(string subKey)
        {
            try
            {
                return configuration.GetSection($"AppSettings:{subKey}").Value ?? "";
            }
            catch (Exception)
            {
                NLogLogger.Info("GetAppSetting key not found");
                return "";
            }
        }

        public static string GetJWTSetting(string subKey)
        {
            try
            {
                return configuration.GetSection($"JWT:{subKey}").Value ?? "";
            }
            catch (Exception)
            {
                NLogLogger.Info("GetJWT key not found");
                return "";
            }
        }

        public static string GenerateAPIKey(string APIKeyConfig)
        {
            try
            {
                var ticks = DateTime.Now.Ticks;
                var plaintextSign = $"{APIKeyConfig}|{ticks}";
                return $"{ticks}.{Encrypt.MD5(plaintextSign)}";
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return string.Empty;
            }
        }

        public static bool CheckAPIKey(string inputAPIKey, string apiKeyConfig, double expiredSecond = 300)
        {
            if (string.IsNullOrWhiteSpace(inputAPIKey) || string.IsNullOrWhiteSpace(apiKeyConfig))
            {
                return false;
            }
            var parts = inputAPIKey.Split('.');
            if (parts.Length != 2 || !long.TryParse(parts[0], out var ticks))
            {
                return false;
            }
            if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
            {
                return false;
            }
            var age = (DateTime.Now - new DateTime(ticks)).TotalSeconds;
            if (age < -5 || age > expiredSecond)
            {
                return false;
            }
            return Encrypt.MD5($"{apiKeyConfig}|{parts[0]}") == parts[1];
        }

        /// <summary>
        /// Lấy config theo cụm AppSettings thay thế cho tất cả các key appSetting từ MVC cũ
        /// </summary>
        /// <param name="subKey"></param>
        /// <param name="defaultNummValue">Giá trị mặc định nếu null hoặc empty</param>
        /// <returns></returns>
        public static string GetAppsetting(string subKey, string defaultNummValue)
        {
            try
            {
                return configuration.GetSection($"AppSettings:{subKey}").Value ?? defaultNummValue;
            }
            catch (Exception)
            {
                NLogLogger.Info("GetAppSetting key not found");
                return defaultNummValue;
            }
        }

        /// <summary>
        /// Lấy config theo cụm Endpoints thay thế cho tất cả các key endpoint asmx
        /// </summary>
        /// <param name="subKey"></param>
        /// <returns></returns>
        public static string GetEndpoint(string subKey)
        {
            try
            {
                return configuration.GetSection($"Endpoints:{subKey}").Value ?? "";
            }
            catch (Exception)
            {
                NLogLogger.Info("GetAppSetting key not found");
                return "";
            }
        }

        /// <summary>
        /// Kiểm tra email có đúng định dạng
        /// </summary>
        /// <param name="email"></param>
        public static bool CheckEmail(string email)
        {
            //Kiểm tra định dạng email
            return Regex.IsMatch(email, @"^([0-9a-z]+[-._+&])*[0-9a-z]+@([-0-9a-z]+[.])+[a-z]{2,6}$", RegexOptions.IgnoreCase);
        }

        /// <summary>
        /// Chuyển có dấu thành ko dấu, replace khoảng trống, ký tự đặc biệt sang "-", dùng cho convert file
        /// </summary>
        /// <param name="sContent"></param>
        /// <returns></returns>
        public static String UCS2Convert(String sContent)
        {
            sContent = sContent.Trim().ToLower();
            var sUTF8Lower = "a|á|à|ả|ã|ạ|ă|ắ|ằ|ẳ|ẵ|ặ|â|ấ|ầ|ẩ|ẫ|ậ|đ|e|é|è|ẻ|ẽ|ẹ|ê|ế|ề|ể|ễ|ệ|i|í|ì|ỉ|ĩ|ị|o|ó|ò|ỏ|õ|ọ|ô|ố|ồ|ổ|ỗ|ộ|ơ|ớ|ờ|ở|ỡ|ợ|u|ú|ù|ủ|ũ|ụ|ư|ứ|ừ|ử|ữ|ự|y|ý|ỳ|ỷ|ỹ|ỵ";

            var sUCS2Lower = "a|a|a|a|a|a|a|a|a|a|a|a|a|a|a|a|a|a|d|e|e|e|e|e|e|e|e|e|e|e|e|i|i|i|i|i|i|o|o|o|o|o|o|o|o|o|o|o|o|o|o|o|o|o|o|u|u|u|u|u|u|u|u|u|u|u|u|y|y|y|y|y|y";

            var aUTF8Lower = sUTF8Lower.Split(new[] { '|' });

            var aUCS2Lower = sUCS2Lower.Split(new[] { '|' });

            var l = aUTF8Lower.GetUpperBound(0);

            for (var i = 1; i < l; i++)
            {
                sContent = sContent.Replace(aUTF8Lower[i], aUCS2Lower[i]);
            }
            sContent = sContent.Replace(" ", "-");
            var list = new List<string> { "/", "?", "&", ":", "#", "*", "\"", "@", "%", "$", "!", "~" };
            sContent = list.Aggregate(sContent, (current, str) => current.Replace(str, "-"));

            const string filter = "-0123456789abcdefghijklmnopqrstuvwxyz";
            var s = "";
            l = sContent.Length;
            for (var i = 0; i < l; i++)
            {
                if (filter.IndexOf(sContent[i]) >= 0)
                {
                    s = s + sContent[i];
                }
            }

            return s;
        }

        /// <summary>
        /// ThangNN: Chuyển có dấu thành ko dấu, tối ưu hơn hàm trên
        /// </summary>
        /// <param name="s"></param>
        /// <returns></returns>
        public static string ConvertUCS2(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return s;
            Regex regex = new Regex("\\p{IsCombiningDiacriticalMarks}+");
            string temp = s.Normalize(System.Text.NormalizationForm.FormD);
            return regex.Replace(temp, string.Empty).Replace('\u0111', 'd').Replace('\u0110', 'D');
        }

        /// <summary>
        /// Newtonsoft.Json.JsonConvert.SerializeObject NullValueHandling.Ignore
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static string Serializer(dynamic data, string logId = "")
        {
            if (data == null)
            {
                NLogLogger.LogInfo(logId + " |data is null");
                return "";
            }

            var dataSerializer = Newtonsoft.Json.JsonConvert.SerializeObject(data, new Newtonsoft.Json.JsonSerializerSettings
            {
                NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore
            });

            if (!string.IsNullOrEmpty(logId))
            {
                NLogLogger.LogInfo(logId + " |dataSerializer:" + dataSerializer);
            }

            return dataSerializer;
        }



        #region Utils

        public static bool IsAlpha
        {
            get
            {
                var isAlpha = configuration.GetSection("EnvironmentConfig:IsAlpha").Exists() ? configuration.GetSection("EnvironmentConfig:IsAlpha").Value : "";
                if (string.IsNullOrEmpty(isAlpha)) return false;
                return isAlpha.Trim() == "1" ? true : false;
            }
        }

        public static bool IsBeta
        {
            get
            {
                var isBeta = configuration.GetSection("EnvironmentConfig:IsBeta").Exists() ? configuration.GetSection("EnvironmentConfig:IsBeta").Value : "";
                if (string.IsNullOrEmpty(isBeta)) return false;
                return isBeta.Trim() == "1" ? true : false;
            }
        }

        public static string GenerateSign(string dataSign, string keySign)
        {
            var sign = string.Empty;
            try
            {
                var ticks = DateTime.Now.Ticks;
                var plaintextSign = string.Format("{0}|{1}|{2}", dataSign, keySign, ticks);
                sign = string.Format("{0}.{1}", ticks, Encrypt.MD5(plaintextSign));
                return sign;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return sign;
            }
        }

        public static bool CheckSign(string sign, string dataSign, string keySign, bool signExpired = false, double expiredSecond = 0)
        {
            try
            {
                if (string.IsNullOrEmpty(sign) || string.IsNullOrEmpty(keySign)) return false;
                var signArr = sign.Split('.');
                if (signArr.Length != 2) return false;
                var ticks = signArr[0];
                var plaintextSign = string.Format("{0}|{1}|{2}", dataSign, keySign, ticks);
                var compareSign = Encrypt.MD5(plaintextSign);
                if (signExpired && (DateTime.Now > new DateTime(Convert.ToInt64(signArr[0])).AddSeconds(expiredSecond))) return false;
                return compareSign != signArr[1] ? false : true;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return false;
            }
        }

        public static bool IsNumber(string strNumber)
        {
            return !new Regex("[^0-9]").IsMatch(strNumber);
            //const string MatchNumber = @"^[0-9]$";
            //return System.Text.RegularExpressions.Regex.IsMatch(strNumber, MatchNumber);
        }

        public static bool IsEmail(string email)
        {
            string strRegex = @"^([a-zA-Z0-9_\-\.]+)@((\[[0-9]{1,3}" +
                   @"\.[0-9]{1,3}\.[0-9]{1,3}\.)|(([a-zA-Z0-9\-]+\" +
                   @".)+))([a-zA-Z]{2,4}|[0-9]{1,3})(\]?)$";
            Regex re = new Regex(strRegex);
            if (re.IsMatch(email))
                return (true);
            else
                return (false);
        }
        /// <summary>
        /// Kiểm tra số điện thoại Việt Nam
        /// </summary>
        /// <param name="phoneNumber"></param>
        /// <returns></returns>
        public static bool IsValidVietnamesePhoneNumber(string phoneNumber)
        {
            if (string.IsNullOrEmpty(phoneNumber)) return false;

            // Pattern chấp nhận:
            // 0 + đầu mạng + 8 số (Tổng 10)
            // 84 + đầu mạng + 8 số (Tổng 11)
            // Hoặc trường hợp đặc biệt khác có 9 số đuôi
            string pattern = @"^(0|84)(3|5|7|8|9)\d{8,}$";

            return Regex.IsMatch(phoneNumber, pattern, RegexOptions.Compiled);
        }

        public static bool IsValidPhoneNumber(string phoneNumber)
        {
            if (string.IsNullOrEmpty(phoneNumber)) return false;

            // Giải thích Pattern:
            // ^     : Bắt đầu chuỗi
            // \d    : Là chữ số (0-9)
            // {10,} : Có ít nhất 10 ký tự, không giới hạn tối đa
            // $     : Kết thúc chuỗi
            string pattern = @"^\d{10,}$";

            return Regex.IsMatch(phoneNumber, pattern);
        }

        /// <summary>
        /// Kiểm tra độ mạnh của password
        /// pass phải từ 6-18 ký tự, bao gồm cả chữ hoa, thường và số
        /// </summary>
        /// <param name="password"></param>
        /// <returns></returns>
        public static bool IsPasswordStrong(string password)
        {
            //ThangNN: Sửa theo rule pay 2.0, password chỉ cần số và ký tự thường
            //return Regex.IsMatch(password, @"^(?=.{6,18})(?=.*\d)(?=.*[a-z])(?=.*[A-Z]).*$");
            return Regex.IsMatch(password, @"^(?=.{6,18})(?=.*\d)(?=.*[a-z]).*$");
        }

        public static string RemoveVietnameseAccent(string text)
        {
            string normalized = text.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();

            foreach (char c in normalized)
            {
                UnicodeCategory uc = Char.GetUnicodeCategory(c);
                if (uc != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(c);
                }
            }

            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        public static bool CheckXSSInput(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return false;
            }

            string[] XSSTagStringsForDoubleOpening = {"iframe","script","style","input","a","abbr",
                "acronym", "address", "applet", "area", "article","aside","audio","b","base","basefont","bdi","bdo",
                "big","blockquote","body","br","button","canvas","caption","center","cite","code","col","colgroup","datalist",
                "dd","del","details","dfn","dialog","dir","div","dl","dt","em","embed","fieldset","figcaption","figure","font",
                "footer","form","frame","frameset","h1","head","header","hr","html","i","img","ins","kbd","keygen","label","legend","li",
                "link","main","map","mark","menu","menuitem","meta","meter","nav","noframes","noscript","object","ol","optgroup","option",
                "output","p","param","picture","pre","progress","q","rp","rt","ruby","s","samp","section","select","small","source","span",
                "strike","strong","strong","sub","summary","sup","table","tbody","td","textarea","tfoot","th","thead","time","title","tr","track",
                "tt","u","ul","var","video","wbr"};

            string[] XSSHtmlEntities = {"&excl;","&#33;","&#x21;","U+00021", "&quot;", "&num;", "&percnt;", "&amp;", "&apos;", "&lpar;", "&rpar;", "&ast;", "&comma;",
                "&period;","&sol;","&colon;","&semi;","&quest;","&commat;","&lbrack;","&bsol;", "&rbrack;","&Hat","&lowbar;","&grave;", "&lbrace;","&vert;",
                "&rbrace;","&tilde;","&acute;","&lsquo;","&rsquo;","&sbquo;","&ldquo;","&rdquo;", "&#34;","&#x22;","U+00022","U+00023","&#x23;","&#35;","U+00026",
                "&#x26;","&#38;","&#39;","&#x27;","U+00027","U+00028","&#x28;","&#40;","&#41;","&#x29;","U+00029","&#58;","&#x3a;","U+0003A","&#59;","&#x3b;",
                "U+0003B","U+0007B","&#x7b;","&#123;","U+0007D","&#x7d;","&#125;","&lt;","&gt;","&#60;","&#62;"};

            string[] XSSJSFunction = { "onclick","oncontextmenu","ondblclick","onmousedown","onmouseenter","onmouseleave","onmousemove","onmouseover","onmouseout","onmouseup","onkeydown","onkeypress","onkeyup","onabort","onbeforeunload","onerror","onhashchange","onload","onpageshow",
                "onpagehide","onresize","onscroll","onunload","onblur","onchange","onfocus","onfocusin","onfocusout","oninput","oninvalid","onreset","onsearch","onselect","onsubmit","ondrag","ondragend","ondragenter","ondragleave","ondragover","ondragstart",
                "ondrop","oncopy","oncut","onpaste" };
            var checkWords = input.ToLower().Trim().Replace(" ", ""); //take out all space to protect < iframe

            return !(checkWords.StartsWith("<") || XSSHtmlEntities.Any(ent => checkWords.Contains(ent)) || XSSTagStringsForDoubleOpening.Any(tag => checkWords.Contains("<" + tag)) || XSSJSFunction.Any(evt => checkWords.Contains(evt + "=")));
        }

        public static string RequestID(string requestId)
        {
            return !string.IsNullOrEmpty(requestId) ? requestId : DateTime.Now.Ticks.ToString();
        }

        public static string GetRequestID(this string requestId)
        {
            return RequestID(requestId);
        }

        public static string ConvertToDbString(string originString)
        {
            //Remove các ký tự nhạy cảm trong db : |,#,' thành space
            Regex pattern = new Regex("[#|']");
            originString = pattern.Replace(originString, " ");
            //Convert multiple space to single space
            originString = Regex.Replace(originString, @"\s+", " ");
            return originString;
        }
        public static string GetRandomCharacter(int length)
        {
            const string key = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            var keyLenght = key.Length;
            var rnd = new Random();
            var s = "";
            for (var i = 0; i < length; i++)
            {
                s = s + key[rnd.Next(keyLenght)];
            }
            return s;
        }

        /// <summary>
        /// Get ra kiểu email (yahoo, gmail, msn) từ địa chỉ email
        /// </summary>
        /// <param name="emailAddress"></param>
        /// <returns>
        /// 0: Loại khác
        /// 1: Yahoo
        /// 2: gmail
        /// 3: msn
        /// </returns>
        public static int GetEmailType(string emailAddress)
        {
            var listyahoo = new List<string> { "yahoo", "ymail.com", "rocketmail.com" };
            var listgmail = new List<string> { "gmail.com", "googlemail.com" };
            var listmsn = new List<string> { "hotmail.com", "msn.com", "live.com" };
            var domain = emailAddress.Substring(emailAddress.IndexOf('@') + 1);
            if (listyahoo.Exists(e => domain.ToLower().StartsWith(e)))
                return 1;
            if (listgmail.Exists(e => domain.ToLower().StartsWith(e)))
                return 2;
            return listmsn.Exists(e => domain.ToLower().StartsWith(e)) ? 3 : 0;
        }

        public static long GetCurrentTimestamp()
        {
            DateTime Jan1970 = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            TimeSpan span = DateTime.UtcNow - Jan1970;
            return (long)span.TotalMilliseconds;
        }

        public static long GetTimestamp(double addDays = 0, double addHours = 0, double addMinutes = 0, double addMilliseconds = 0)
        {
            DateTime Jan1970 = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            TimeSpan span = DateTime.UtcNow.AddDays(addDays).AddHours(addHours).AddMinutes(addMinutes).AddMilliseconds(addMilliseconds) - Jan1970;
            return (long)span.TotalMilliseconds;
        }

        #endregion
    }


}
