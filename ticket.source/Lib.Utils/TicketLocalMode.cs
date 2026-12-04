#nullable enable

using System;

namespace Lib.Utils;

internal static class TicketLocalMode
{
    internal const string Key = "Ticket:Local:Enabled";
    internal const string LegacyKey = "Ticket:Local:Enabled";
    internal const string EnvironmentKey = "Ticket__Local__Enabled";
    internal const string LegacyEnvironmentKey = "Ticket__Local__Enabled";

    internal static bool IsEnabledInEnvironment() => Resolve(
        Environment.GetEnvironmentVariable(EnvironmentKey),
        Environment.GetEnvironmentVariable(LegacyEnvironmentKey));

    internal static bool Resolve(string? currentValue, string? legacyValue)
    {
        var current = Parse(currentValue, Key);
        var legacy = Parse(legacyValue, LegacyKey);
        if (current.HasValue && legacy.HasValue && current.Value != legacy.Value)
        {
            throw new InvalidOperationException("Conflicting local-mode settings under Ticket and Ticket.");
        }

        return current ?? legacy ?? false;
    }

    private static bool? Parse(string? value, string key)
    {
        if (value == null)
        {
            return null;
        }

        return bool.TryParse(value, out var enabled)
            ? enabled
            : throw new InvalidOperationException($"Invalid boolean setting for {key}.");
    }
}
