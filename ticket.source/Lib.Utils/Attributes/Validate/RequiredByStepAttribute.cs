using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using Newtonsoft.Json;

namespace Lib.Utils.Attributes.Validate
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class RequiredByStepAttribute : ValidationAttribute
    {
        private readonly string _nameProperty = "Step";
        private readonly int[] _step;

        public RequiredByStepAttribute(params int[] step)
        {
            _step = step;
        }
        public override string FormatErrorMessage(string name)
        {
            return string.Format(ErrorMessageString, name);
        }

        protected override ValidationResult IsValid(object value,
            ValidationContext validationContext)
        {
            var otherProperty = validationContext.ObjectType.GetProperty(_nameProperty);
            if (otherProperty == null)
            {
                return new ValidationResult($"{_nameProperty} không được bỏ trống");
            }
            var otherValue = otherProperty.GetValue(validationContext.ObjectInstance);
            var stepValue = 0;

            if (otherValue is int)
            {
                stepValue = (int)otherValue;
            }
            else
            {
                return new ValidationResult($"{_nameProperty} phải là số nguyên");
            }

            foreach (var step in _step)
            {
                if (stepValue == step)
                {
                    if (value is null || (value is string && string.IsNullOrEmpty((string)value)))
                    {
                        return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));
                    }
                }
            }


            return ValidationResult.Success;
        }
    }
}
