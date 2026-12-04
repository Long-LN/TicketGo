using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using Microsoft.SqlServer.Server;

namespace CMS.Helpers
{
    public class DateTimeBinder : IModelBinder
    {
        private static readonly string[] Formats = { "dd/MM/yyyy", "dd/MM/yyyy HH:mm:ss", "dd-MM-yyyy", "dd-MM-yyyy HH:mm:ss", "dd-MM-yyyy HH:mm", "dd-MM-yyyy hh:mm", "dd/MM/yyyy HH:mm", "dd/MM/yyyy hh:mm", "HH:mm", "hh:mm", "yyyy-MM-dd'T'HH:mm:ss" };

        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            var val = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;
            if (string.IsNullOrEmpty(val))
                return Task.CompletedTask;

            foreach (var fmt in Formats)
            {
                if (DateTime.TryParseExact(val, fmt, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                {
                    bindingContext.Result = ModelBindingResult.Success(dt);
                    return Task.CompletedTask;
                }
            }

            bindingContext.ModelState.AddModelError(bindingContext.ModelName, $"Sai định dạng ngày ({string.Join(", ", Formats)})");
            return Task.CompletedTask;
        }
    }

    public class DateTimeBinderProvider : IModelBinderProvider
    {
        public IModelBinder? GetBinder(ModelBinderProviderContext context)
        {
            if (context.Metadata.ModelType == typeof(DateTime) ||
                context.Metadata.ModelType == typeof(DateTime?))
            {
                return new BinderTypeModelBinder(typeof(DateTimeBinder));
            }

            return null;
        }
    }

    public class DateTimeJsonConverter : JsonConverter<DateTime>
    {
        private static readonly string[] Formats = { "dd/MM/yyyy", "dd/MM/yyyy HH:mm:ss", "dd-MM-yyyy", "dd-MM-yyyy HH:mm:ss", "dd-MM-yyyy HH:mm", "dd-MM-yyyy hh:mm", "dd/MM/yyyy HH:mm", "dd/MM/yyyy hh:mm", "HH:mm", "hh:mm" };

        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var val = reader.GetString();
            if (string.IsNullOrEmpty(val))
                return default;

            foreach (var fmt in Formats)
            {
                if (DateTime.TryParseExact(val, fmt, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                    return dt;
            }

            throw new JsonException($"Sai định dạng ngày ({string.Join(", ", Formats)})");
        }

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.ToString("dd/MM/yyyy HH:mm:ss"));
    }
}
