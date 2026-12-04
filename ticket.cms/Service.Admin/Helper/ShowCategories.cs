using Newtonsoft.Json;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Service.Admin.Helper
{
    internal static class ShowCategories
    {
        /// <summary>
        /// Biểu diễn cùng danh sách mã loại hình thành chuỗi phân cách bằng dấu phẩy và mảng JSON cho thủ tục lưu show.
        /// </summary>
        public static (string ShowType, string CategoryIdsJson) Encode(List<int> ids)
        {
            return (string.Join(",", ids.Select(id => id.ToString(CultureInfo.InvariantCulture))), JsonConvert.SerializeObject(ids));
        }

    }
}
