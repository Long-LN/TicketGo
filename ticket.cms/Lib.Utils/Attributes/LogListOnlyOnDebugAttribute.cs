using Newtonsoft.Json;
using System;
using System.Collections;

namespace Lib.Utils.Attributes
{
    /// <summary>
    /// Logs collection values in full only when the root <c>Debug</c> configuration key is
    /// <c>true</c>. When it is <c>false</c>, collection values are logged as <c>[Count:n]</c>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public sealed class LogListOnlyOnDebugAttribute : Attribute
    {
    }

    /// <summary>
    /// Serializes collection values as their item count for parameter logging.
    /// </summary>
    public sealed class CollectionCountJsonConverter : JsonConverter
    {
        /// <inheritdoc />
        public override bool CanRead => false;

        /// <inheritdoc />
        public override bool CanConvert(Type objectType)
        {
            return objectType != typeof(string) && typeof(IEnumerable).IsAssignableFrom(objectType);
        }

        /// <inheritdoc />
        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            var count = 0;
            if (value is ICollection collection)
            {
                count = collection.Count;
            }
            else
            {
                foreach (var item in (IEnumerable)value)
                {
                    count++;
                }
            }

            writer.WriteValue($"[Count:{count}]");
        }

        /// <inheritdoc />
        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            throw new NotSupportedException();
        }
    }
}
