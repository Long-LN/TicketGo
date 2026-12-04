using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using StackExchange.Redis;

namespace Lib.Redis
{
    public static class RedisConvertExtention
    {
        /// <summary>
        /// Sử dụng JsonConvert.DeserializeObject để convert jsonString về 1 object T được chỉ định sẵn.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="jsonString"></param>
        /// <returns>Trả về 1 object kiểu T từ json đã cho. Hoặc default(T) json không hợp lệ</returns>
        public static T ToObject<T>(this RedisValue jsonString)
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(jsonString);
            }
            catch (JsonReaderException jsonReaderException)
            {
                Console.WriteLine($"JsonReaderException: {jsonReaderException.Message}");
            }
            catch (JsonSerializationException jsonSerializationException)
            {
                Console.WriteLine($"JsonSerializationException: {jsonSerializationException.Message}");
            }
            catch (Exception e)
            {
                Console.WriteLine($"Exception: {e.Message}");
            }

            return default(T);
        }
    }
}
