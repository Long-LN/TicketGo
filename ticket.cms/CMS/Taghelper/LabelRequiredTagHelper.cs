using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using System.ComponentModel.DataAnnotations;
using System.Linq;

[HtmlTargetElement("label", Attributes = "asp-for")]
public class LabelRequiredTagHelper : TagHelper
{
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        // Lấy ModelExpression từ thuộc tính asp-for
        var modelExpression = context.AllAttributes["asp-for"]?.Value as ModelExpression;
        var metadata = modelExpression?.Metadata;

        if (metadata != null)
        {
            // 1. Kiểm tra trực tiếp attribute [Required]
            var hasRequiredAttribute = metadata.ValidatorMetadata.Any(a => a is RequiredAttribute);

            // 2. Kiểm tra xem nó có phải là kiểu Value Type không cho phép null (int, DateTime,...) hay không
            // Metadata.IsRequired sẽ đúng nếu là [Required] HOẶC là Non-nullable value type
            var isNonNullableValueType = metadata.IsRequired;

            if (hasRequiredAttribute || isNonNullableValueType)
            {
                // Tránh chèn trùng nếu label đã có nội dung tương tự
                output.PostContent.AppendHtml(" <span class='text-danger'>*</span>");
            }
        }
    }
}