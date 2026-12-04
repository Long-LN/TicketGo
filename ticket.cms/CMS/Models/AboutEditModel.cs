using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace CMS.Models;

public sealed class AboutEditModel
{
    // Empty HTML is an intentional clear; an omitted field is invalid.
    [BindRequired]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? ContentHTML { get; set; }
}
