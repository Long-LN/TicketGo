using System;
using System.Collections.Generic;
using System.Text;

namespace Lib.Utils.Extentions
{
    public static class NumberExtentions
    {
        public static string ToVND(this int? number)
        {
            return (number ?? 0).ToString("N0", new System.Globalization.CultureInfo("vi-VN"));
        }
        public static string ToVND(this int number)
        {
            return number.ToString("N0", new System.Globalization.CultureInfo("vi-VN"));
        }
        public static string ToVND(this decimal? number)
        {
            return (number ?? 0).ToString("N0", new System.Globalization.CultureInfo("vi-VN"));
        }
        public static string ToVND(this decimal number)
        {
            return number.ToString("N0", new System.Globalization.CultureInfo("vi-VN"));
        }
        public static string ToVND(this double? number)
        {
            return (number ?? 0).ToString("N0", new System.Globalization.CultureInfo("vi-VN"));
        }
        public static string ToVND(this double number)
        {
            return number.ToString("N0", new System.Globalization.CultureInfo("vi-VN"));
        }
        public static string ToVND(this long? number)
        {
            return (number ?? 0).ToString("N0", new System.Globalization.CultureInfo("vi-VN"));
        }
        public static string ToVND(this long number)
        {
            return number.ToString("N0", new System.Globalization.CultureInfo("vi-VN"));
        }
        public static string ToVND(this float? number)
        {
            return (number ?? 0).ToString("N0", new System.Globalization.CultureInfo("vi-VN"));
        }
        public static string ToVND(this float number)
        {
            return number.ToString("N0", new System.Globalization.CultureInfo("vi-VN"));
        }
    }
}
