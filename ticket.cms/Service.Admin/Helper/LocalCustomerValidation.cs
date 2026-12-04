using System.Text.RegularExpressions;

namespace Service.Admin.Helper;

internal static class LocalCustomerValidation
{
    internal static string? ValidateProfile(string? email, string? phone, string? fullname, DateTime? dateOfBirth, byte? gender, int? limit)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Trim().Length > 100 || !Regex.IsMatch(email.Trim(), @"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)))
        {
            return "Email không hợp lệ.";
        }
        if (string.IsNullOrWhiteSpace(phone) || !Regex.IsMatch(phone.Trim(), @"^(?:0|\+84)[0-9]{9,10}$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)))
        {
            return "Số điện thoại không hợp lệ.";
        }
        if (string.IsNullOrWhiteSpace(fullname) || fullname.Trim().Length > 50)
        {
            return "Họ tên phải có từ 1 đến 50 ký tự.";
        }
        if (dateOfBirth?.Date > DateTime.UtcNow.AddHours(7).Date)
        {
            return "Ngày sinh không hợp lệ.";
        }
        if (gender.HasValue && gender.Value > 2)
        {
            return "Giới tính không hợp lệ.";
        }
        if (!limit.HasValue || limit.Value <= 0)
        {
            return "Hạn mức phải là số nguyên dương.";
        }
        return null;
    }
}
