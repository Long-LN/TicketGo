using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Lib.Utils.Attributes.Validate
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class DataSignAttribute : ValidationAttribute
    {
        /// <summary>
        /// Thời gian hết hạn chữ ký (Tính bằng giây)
        /// </summary>
        public double ExpiredSecond { get; set; } = 0;
        /// <summary>
        /// DataSign ngoài các dữ liệu theo trường các trường Input (Sẽ được chèn phía sau cùng DataSign. VD: {AccountName}{AccountID}[ExtendDatasign])
        /// </summary>
        public string ExtendDatasign { get; set; } = string.Empty;
        public string KeyConfigName { get; set; } = "LegacyApp_KeySign";

        private readonly string[] _args;
        private bool _signExpired = false;

        public DataSignAttribute(params string[] args)
        {
            _args = args;
        }
        public override string FormatErrorMessage(string name)
        {
            return string.Format(ErrorMessageString, name);
        }

        protected override ValidationResult IsValid(object value,
            ValidationContext validationContext)
        {
            if (ExpiredSecond > 0)
            {
                _signExpired = true;
            }
            if (value is string || value is null)
            {
                if (string.IsNullOrEmpty((string)value))
                {
                    return ValidationResult.Success;
                }
            }
            else
            {
                return new ValidationResult($"{validationContext.DisplayName} phải là 1 chuỗi ký tự");
            }

            var dataSign = "";
            foreach (var arg in _args)
            {
                var argProperty = validationContext.ObjectType.GetProperty(arg);
                if (argProperty == null)
                {
                    return new ValidationResult($"Chữ ký không hợp lệ hoặc hết hạn");
                }
                var argValue = argProperty.GetValue(validationContext.ObjectInstance);
                dataSign += argValue?.ToString() ?? string.Empty;
            }
            dataSign += ExtendDatasign;
            var keySign = Config.GetAppsetting(KeyConfigName);
            NLogLogger.LogInfo($"value: {value}, dataSign: {dataSign}, keySignConfig: {KeyConfigName}, _signExpired: {_signExpired}, ExpiredSecond: {ExpiredSecond}");
            Console.WriteLine($"value: {value}, dataSign: {dataSign}, keySignConfig: {KeyConfigName}, _signExpired: {_signExpired}, ExpiredSecond: {ExpiredSecond}");
            if (!Config.CheckSign((string)value, dataSign, keySign, _signExpired, ExpiredSecond))
            {
                return new ValidationResult($"Chữ ký không hợp lệ hoặc hết hạn");
            }

            return ValidationResult.Success;
        }
    }
}
