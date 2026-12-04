using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Lib.Utils;

namespace CMS.Models;

public sealed class CustomerPhoneAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value == null)
        {
            return ValidationResult.Success;
        }
        var local = Config.configuration.GetValue<bool>("Ticket:Local:Enabled");
        var pattern = local ? @"^(?:0|\+84)[0-9]{9,10}$" : @"^\d{10}$";
        var phone = local ? value.ToString()?.Trim() : value.ToString();
        if (Regex.IsMatch(phone ?? string.Empty, pattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)))
        {
            return ValidationResult.Success;
        }
        return new ValidationResult(local ? "Số điện thoại Việt Nam phải bắt đầu bằng 0 hoặc +84." : "Số điện thoại không đúng định dạng (10 chữ số).");
    }
}
