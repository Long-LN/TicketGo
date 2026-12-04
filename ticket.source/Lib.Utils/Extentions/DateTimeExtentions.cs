using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Lib.Utils.Extentions
{
    public static class DateTimeExtentions
    {
        public static string ToStringDDMMYYYY(this DateTime? dateTime)
        {
            return (dateTime ?? DateTime.MinValue).ToString("dd/MM/yyyy");
        }

        public static string ToStringDDMMYYYY(this DateTime dateTime)
        {
            return dateTime.ToString("dd/MM/yyyy");
        }


        public static string ToStringDDMMYYYYHHmm(this DateTime? dateTime)
        {
            return (dateTime ?? DateTime.MinValue).ToString("dd/MM/yyyy HH:mm");
        }
        public static string ToStringDDMMYYYYHHmm(this DateTime dateTime)
        {
            return dateTime.ToString("dd/MM/yyyy HH:mm");
        }

        public static bool IsExpired(this DateTime? dateTime)
        {
            return (dateTime ?? DateTime.MinValue) < DateTime.Now;
        }

        public static bool IsExpired(this DateTime? dateTime, TimeSpan timeSpan)
        {
            return (dateTime ?? DateTime.MinValue).Add(timeSpan) < DateTime.Now;
        }

        public static bool IsExpired(this DateTime dateTime)
        {
            return dateTime < DateTime.Now;
        }

        public static bool IsExpired(this DateTime dateTime, TimeSpan timeSpan)
        {
            return dateTime.Add(timeSpan) < DateTime.Now;
        }
    }

}
