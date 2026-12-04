using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace Lib.Utils.Attributes
{
    public class ViValidationMetadataProvider : IValidationMetadataProvider
    {
        public void CreateValidationMetadata(ValidationMetadataProviderContext context)
        {
            // Trích xuất RequiredAttribute (cả ngầm định cho loại <Nullable>enable</Nullable> và tường minh)
            var requiredAttribute = context.ValidationMetadata.ValidatorMetadata
                .OfType<RequiredAttribute>()
                .FirstOrDefault();

            if (requiredAttribute != null && string.IsNullOrEmpty(requiredAttribute.ErrorMessage) && requiredAttribute.ErrorMessageResourceName == null)
            {
                // Cập nhật ErrorMessage sang tiếng Việt
                requiredAttribute.ErrorMessage = "{0} không được để trống!";
            }
        }
    }
}
