// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using System.Text.Json;

namespace BjjEire.Seeder.UnitTests;

public sealed class RelativeDateTimeConverterTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 06, 15, 12, 00, 00, TimeSpan.Zero);

    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new RelativeDateTimeConverter(new FixedTimeProvider(FixedNow)) },
    };

    private static DateTime? Deserialize(string json)
        => JsonSerializer.Deserialize<DateTime?>(json, Options);

    [Fact]
    public void Now_ResolvesToCurrentInstant()
        => Deserialize("\"now\"").ShouldBe(FixedNow.UtcDateTime);

    [Theory]
    [InlineData("\"now+7d\"", 7 * 24)]
    [InlineData("\"now-30d\"", -30 * 24)]
    [InlineData("\"now+12h\"", 12)]
    public void RelativeToken_ResolvesRelativeToNow(string json, int expectedHoursOffset)
        => Deserialize(json).ShouldBe(FixedNow.UtcDateTime.AddHours(expectedHoursOffset));

    [Fact]
    public void MinutesUnit_Resolves()
        => Deserialize("\"now+90m\"").ShouldBe(FixedNow.UtcDateTime.AddMinutes(90));

    [Fact]
    public void WhitespaceAndCasing_AreTolerated()
        => Deserialize("\"NOW + 7 d\"").ShouldBe(FixedNow.UtcDateTime.AddDays(7));

    [Fact]
    public void AbsoluteIsoString_IsParsedLiterally()
        => Deserialize("\"2026-01-02T03:04:05Z\"").ShouldBe(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc));

    [Fact]
    public void Null_ReturnsNull()
        => Deserialize("null").ShouldBeNull();

    [Theory]
    [InlineData("\"now+5w\"")]  // unsupported unit
    [InlineData("\"nowish\"")]  // trailing junk
    [InlineData("\"now+d\"")]   // missing magnitude
    public void MalformedRelativeToken_Throws(string json)
        => Should.Throw<JsonException>(() => Deserialize(json));

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
