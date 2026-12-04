using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CMS.Helpers
{
    /// <summary>
    /// Chuyển danh sách giá trị cốt lõi và vai trò của show giữa JSON và dữ liệu form.
    /// </summary>
    public static class ShowContent
    {
        /// <summary>
        /// Đọc danh sách nội dung để hiển thị, phân biệt chưa có nội dung với JSON không hợp lệ.
        /// </summary>
        /// <returns>Danh sách rỗng nếu nội dung trống hoặc là JSON null; null nếu không đọc được danh sách đối tượng.</returns>
        /// <remarks>Khi trả null, giữ JSON gốc cho đến khi người dùng chủ động sửa phần nội dung này.</remarks>
        public static List<T>? Read<T>(string? json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new();
            }
            try
            {
                var token = JToken.Parse(json);
                if (token.Type == JTokenType.Null)
                {
                    return new();
                }
                if (token is not JArray array || array.Any(item => item.Type != JTokenType.Object))
                {
                    return null;
                }
                return array.ToObject<List<T>>();
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Chuyển danh sách nội dung đã sửa thành JSON, trả null nếu danh sách không có mục nào.
        /// </summary>
        public static string? Write<T>(List<T>? rows)
        {
            return rows == null || rows.Count == 0
                ? null : JsonConvert.SerializeObject(rows);
        }
    }
}
