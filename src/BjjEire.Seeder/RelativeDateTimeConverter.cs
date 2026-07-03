// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace BjjEire.Seeder;

/// <summary>
/// Deserializes nullable date-time values that may be expressed relative to seed
/// time, e.g. "now", "now+7d", "now-30d", "now+12h". Absolute ISO-8601 strings
/// are parsed unchanged.
///
/// This lets deterministic fixtures (acceptance anchors) keep a fixed relationship
/// to "now" in every environment — docker, minikube, staging — instead of relying
/// on fixed calendar dates that drift out of the API's time-based filters as the
/// wall clock advances. It is the read-only counterpart to pinning the server
/// clock, which is not viable when the same suite runs against shared environments.
///
/// Only nullable <see cref="DateTime"/> members are token-aware; non-nullable
/// <see cref="DateTime"/> fields are always parsed literally. This converter is
/// registered only for the test dataset (data-test/**), never for production data.
/// </summary>
internal sealed partial class RelativeDateTimeConverter(TimeProvider? timeProvider = null) : JsonConverter<DateTime?>
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    [GeneratedRegex(
        @"^now(?:\s*(?<sign>[+-])\s*(?<value>\d+)\s*(?<unit>[dhm]))?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RelativeTokenRegex();

    public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        if (reader.TokenType == JsonTokenType.String)
        {
            string raw = reader.GetString()!;
            if (TryResolveRelative(raw, out DateTime resolved))
                return resolved;

            // A value that looks like a relative token but did not parse is a
            // mistake in the fixture — fail loudly rather than as a vague
            // DateTime.Parse error further down.
            if (raw.TrimStart().StartsWith("now", StringComparison.OrdinalIgnoreCase))
                throw new JsonException(
                    $"Invalid relative date token '{raw}'. Expected 'now' optionally followed by a signed " +
                    "offset such as '+7d', '-30d', or '+12h' (units: d = days, h = hours, m = minutes).");

            return DateTime.Parse(
                raw,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
        }

        return reader.GetDateTime();
    }

    public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
    {
        if (value is null)
            writer.WriteNullValue();
        else
            writer.WriteStringValue(value.Value.ToUniversalTime());
    }

    private bool TryResolveRelative(string raw, out DateTime resolved)
    {
        resolved = default;

        Match match = RelativeTokenRegex().Match(raw.Trim());
        if (!match.Success)
            return false;

        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        if (!match.Groups["value"].Success)
        {
            resolved = now;
            return true;
        }

        int magnitude = int.Parse(match.Groups["value"].Value, CultureInfo.InvariantCulture);
        if (match.Groups["sign"].Value == "-")
            magnitude = -magnitude;

        resolved = match.Groups["unit"].Value.ToLowerInvariant() switch
        {
            "d" => now.AddDays(magnitude),
            "h" => now.AddHours(magnitude),
            "m" => now.AddMinutes(magnitude),
            _ => now,
        };
        return true;
    }
}
