using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Lib.Utils;

namespace CMS.Models;

public sealed class CustomerEmailAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value == null)
        {
            return ValidationResult.Success;
        }
        var email = value.ToString() ?? string.Empty;
        if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
        {
            email = email.Trim();
        }
        if (Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)))
        {
            return ValidationResult.Success;
        }
        return new ValidationResult("Email không đúng định dạng.");
    }
}
