using System;
using System.Collections.Generic;
using System.Linq;

namespace Model.Admin
{
    /// <summary>
    /// Kiểm tra thông tin bắt buộc và giới hạn độ dài khi lưu show.
    /// </summary>
    public static class ShowValidation
    {
        /// <summary>
        /// Kiểm tra tên show, loại hình và đối tượng khán giả.
        /// </summary>
        /// <returns>Thông báo lỗi đầu tiên, hoặc null nếu các thông tin được kiểm tra hợp lệ.</returns>
        public static string? Validate(string name, List<int>? categories, string? audience = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "Vui lòng nhập tên show.";
            }
            if (name.Length > 150)
            {
                return "Tên show không được vượt quá 150 ký tự.";
            }
            if (categories == null || categories.Count == 0 || categories.Any(id => id <= 0))
            {
                return "Vui lòng chọn loại hình.";
            }
            if (audience?.Length > 100)
            {
                return "Đối tượng không được vượt quá 100 ký tự.";
            }
            return null;
        }
    }
}
