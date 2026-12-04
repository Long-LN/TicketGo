using System;
using System.Collections.Generic;
using System.Text;

namespace Lib.Utils.Extentions
{
    public static class StringExtentions
    {
        /// <summary>
        /// Mã hóa normal text về HTML Text
        /// </summary>
        /// <param name="unicodeText">Xâu cần mã hóa</param>
        /// <returns>Xâu mã hóa</returns>
        public static string HtmlEncode(this string unicodeText)
        {
            string encoded = string.Empty;
            if (unicodeText == null) { return string.Empty; }
            foreach (char c in unicodeText)
            {
                switch (c)
                {
                    case '&':
                        encoded += "&amp;";
                        break;
                    case '<':
                        encoded += "&lt;";
                        break;
                    case '>':
                        encoded += "&gt;";
                        break;
                    case '"':
                        encoded += "&quot;";
                        break;
                    default:
                        encoded += c;
                        break;
                }
            }
            encoded = encoded.Replace("\r\n", "<br/>");
            encoded = encoded.Replace("\n", "<br/>");
            return encoded;
        }
    }
}
