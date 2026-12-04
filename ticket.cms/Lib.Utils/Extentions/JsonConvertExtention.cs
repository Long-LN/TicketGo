using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace Lib.Utils.Extentions
{
    public static class JsonConvertExtention
    {
        /// <summary>
        /// Sử dụng JsonConvert.DeserializeObject để convert jsonString về 1 object T được chỉ định sẵn.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="jsonString"></param>
        /// <returns>Trả về 1 object kiểu T từ json đã cho. Hoặc default(T) json không hợp lệ</returns>
        public static T StringToObject<T>(this string jsonString)
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(jsonString);
            }
            catch (JsonReaderException jsonReaderException)
            {
                Console.WriteLine($"JsonReaderException: {jsonReaderException.Message}");
                NLogLogger.LogInfo($"JsonReaderException: {jsonReaderException.Message}");
            }
            catch (JsonSerializationException jsonSerializationException)
            {
                Console.WriteLine($"JsonSerializationException: {jsonSerializationException.Message}");
                NLogLogger.LogInfo($"JsonSerializationException: {jsonSerializationException.Message}");
            }
            catch (Exception e)
            {
                Console.WriteLine($"Exception: {e.Message}");
                NLogLogger.LogInfo($"Exception: {e.Message}");
            }

            return default(T);
        }

        /// <summary>
        /// Tuần tự hóa 1 object về dạng json String. 
        /// </summary>
        /// <param name="jsonObject"></param>
        /// <returns>Trả về 1 chuỗi có dạng json</returns>
        public static string ObjectToString(this object jsonObject, JsonSerializerSettings settings = null)
        {
            return JsonConvert.SerializeObject(jsonObject, settings);
        }

    }
}
