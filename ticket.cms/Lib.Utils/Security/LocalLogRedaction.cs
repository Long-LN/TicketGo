using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Lib.Utils.Logging;

// This changes log representations only. Never pass its output to a service or database.
public static class LocalLogRedaction
{
    private const string Hidden = "[REDACTED]";
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(100);
    private static readonly Regex Bearer = new(@"\bBearer\s+[^\s,;""']+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);
    private static readonly Regex NamedValue = new(
        "(?<name>[\\\"']?[a-z0-9_-]*(?:password|passwd|pwd|secret|token|qr[-_]?code[-_]?hash|authorization|api[-_ ]?key|signing[-_]?key|private[-_]?key|access[-_]?key|connection[-_]?string|cookie|cms[-_]?actor)[a-z0-9_-]*[\\\"']?\\s*[:=]\\s*)(?:\\\"(?:\\\\.|[^\\\"\\\\])*\\\"|'(?:\\\\.|[^'\\\\])*'|[^\\s;,}\\]]+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    private static bool IsLocal
    {
        get
        {
            return bool.TryParse(Config.configuration?["Ticket:Local:Enabled"], out var enabled) && enabled;
        }
    }

    private static bool IsSensitive(string name)
    {
        var normalized = new string(name.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
        return new[] { "password", "passwd", "pwd", "secret", "token", "authorization", "apikey", "signingkey",
            "privatekey", "accesskey", "connectionstring", "cookie", "cmsactor", "credentials", "qrcodehash" }.Any(normalized.Contains);
    }

    public static string SerializeParameter(string name, object? value, JsonSerializerSettings settings)
    {
        if (!IsLocal)
        {
            return JsonConvert.SerializeObject(value, settings);
        }
        if (IsSensitive(name))
        {
            return JsonConvert.SerializeObject(Hidden);
        }
        try
        {
            var serialized = JsonConvert.SerializeObject(value, settings);
            return RedactToken(JToken.Parse(serialized), 0).ToString(Formatting.None);
        }
        catch (Exception)
        {
            // A logging failure must neither reveal an unparsed value nor prevent the operation.
            return JsonConvert.SerializeObject(Hidden);
        }
    }

    private static JToken RedactToken(JToken token, int depth)
    {
        if (depth > 32)
        {
            return new JValue(Hidden);
        }
        if (token is JObject document)
        {
            var label = document.Properties().FirstOrDefault(property =>
                property.Name is "ParameterName" or "Key" or "Name")?.Value.Value<string>();
            foreach (var property in document.Properties().ToArray())
            {
                if (IsSensitive(property.Name) || (property.Name == "Value" && label != null && IsSensitive(label)))
                {
                    property.Value = new JValue(Hidden);
                }
                else
                {
                    property.Value = RedactToken(property.Value, depth + 1);
                }
            }
        }
        else if (token is JArray array)
        {
            for (var index = 0; index < array.Count; index++)
            {
                array[index] = RedactToken(array[index], depth + 1);
            }
        }
        else if (token.Type == JTokenType.String)
        {
            var value = token.Value<string>() ?? string.Empty;
            var trimmed = value.TrimStart();
            if (trimmed.StartsWith("{") || trimmed.StartsWith("["))
            {
                try
                {
                    return new JValue(RedactToken(JToken.Parse(value), depth + 1).ToString(Formatting.None));
                }
                catch (JsonException)
                {
                    return new JValue(Hidden);
                }
            }
            return new JValue(RedactNamedValues(value));
        }
        return token;
    }

    private static string RedactNamedValues(string value)
    {
        var result = Bearer.Replace(value, "Bearer " + Hidden);
        return NamedValue.Replace(result, match => match.Groups["name"].Value + "\"" + Hidden + "\"");
    }

    public static string Message(string message)
    {
        if (!IsLocal || string.IsNullOrEmpty(message))
        {
            return message;
        }
        try
        {
            var output = new StringBuilder();
            var position = 0;
            while (position < message.Length)
            {
                var start = message.IndexOfAny(['{', '['], position);
                if (start < 0)
                {
                    output.Append(message, position, message.Length - position);
                    break;
                }
                output.Append(message, position, start - position);
                var end = FindJsonEnd(message, start);
                if (end < 0)
                {
                    output.Append(Hidden);
                    break;
                }
                var candidate = message.Substring(start, end - start + 1);
                try
                {
                    output.Append(RedactToken(JToken.Parse(candidate), 0).ToString(Formatting.None));
                    position = end + 1;
                }
                catch (JsonException)
                {
                    // A log prefix such as [Input] is not JSON; continue scanning its content.
                    output.Append(message[start]);
                    position = start + 1;
                }
            }
            var sanitized = RedactNamedValues(output.ToString());
            foreach (var path in new[] { "Ticket:Local:Database:Password", "Ticket:Local:AdminApiKey", "Ticket:Local:AdminActorSigningKey" })
            {
                var secret = Config.configuration?[path];
                if (!string.IsNullOrEmpty(secret))
                {
                    sanitized = sanitized.Replace(secret, Hidden, StringComparison.Ordinal);
                }
            }
            return sanitized;
        }
        catch (Exception)
        {
            return Hidden;
        }
    }

    private static int FindJsonEnd(string text, int start)
    {
        var depth = 0;
        var quoted = false;
        var escaped = false;
        for (var index = start; index < text.Length; index++)
        {
            var character = text[index];
            if (quoted)
            {
                if (escaped)
                {
                    escaped = false;
                }
                else if (character == '\\')
                {
                    escaped = true;
                }
                else if (character == '"')
                {
                    quoted = false;
                }
            }
            else if (character == '"')
            {
                quoted = true;
            }
            else if (character is '{' or '[')
            {
                depth++;
            }
            else if (character is '}' or ']')
            {
                depth--;
                if (depth == 0)
                {
                    return index;
                }
            }
        }
        return -1;
    }
}
