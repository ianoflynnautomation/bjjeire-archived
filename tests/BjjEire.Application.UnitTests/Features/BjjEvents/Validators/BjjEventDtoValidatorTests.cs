// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

// Tests for BjjEventDtoValidator.
// Uses real validator instances (no mocking) to verify FluentValidation rules
// for all fields including nested validators (organiser, schedule, pricing, location).

using BjjEire.Application.Common.DTOs;
using BjjEire.Application.Common.Validators;
using BjjEire.Application.Features.BjjEvents.DTOs;
using BjjEire.Application.Features.BjjEvents.Validators;
using BjjEire.Domain.Enums;

using FluentValidation.Results;

using Shouldly;

namespace BjjEire.Application.UnitTests.Features.BjjEvents.Validators;

[Trait("Feature", "BjjEvents")]
[Trait("Category", "Unit")]
public sealed class BjjEventDtoValidatorTests
{
    private readonly BjjEventDtoValidator _validator;

    public BjjEventDtoValidatorTests()
    {
        GeoCoordinatesDtoValidator geoValidator = new();
        LocationDtoValidator locationValidator = new(geoValidator);
        SocialMediaDtoValidator socialMediaValidator = new();
        OrganizerDtoValidator organizerValidator = new();
        BjjEventScheduleDtoValidator scheduleValidator = new();
        PricingModelDtoValidator pricingValidator = new();

        _validator = new BjjEventDtoValidator(
            organizerValidator,
            socialMediaValidator,
            scheduleValidator,
            pricingValidator,
            locationValidator);
    }

    // ─── Happy path ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Validate_ValidDto_PassesWithNoErrors()
    {
        ValidationResult result = await _validator.ValidateAsync(BjjEventTestData.ValidDto());

        result.IsValid.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
    }

    // ─── Id ───────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("not-an-objectid")]
    [InlineData("12345")]
    [InlineData("ZZZZZZZZZZZZZZZZZZZZZZZZ")]
    public async Task Validate_InvalidId_FailsWithIdFormatError(string badId)
    {
        BjjEventDto dto = BjjEventTestData.ValidDto(badId);

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Id");
    }

    // ─── Name ─────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Validate_BlankName_FailsWithRequiredError(string name)
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Name = name;

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Name");
    }

    [Fact]
    public async Task Validate_NameExceeds100Chars_FailsWithMaxLengthError()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Name = new string('A', 101);

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Name" && e.ErrorCode == "MAX_LENGTH_EXCEEDED");
    }

    [Fact]
    public async Task Validate_NameAtMaxLength_Passes()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Name = new string('A', 100);

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeTrue();
    }

    // ─── Organiser ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Validate_NullOrganiser_FailsWithNotNullError()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Organiser = null!;

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Organiser" && e.ErrorCode == "NOT_NULL");
    }

    [Fact]
    public async Task Validate_OrganiserWithEmptyName_FailsWithRequiredError()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Organiser = new OrganizerDto { Name = "", Website = "" };

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName.Contains("Name"));
    }

    [Fact]
    public async Task Validate_OrganiserWithInvalidWebsite_FailsWithUrlError()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Organiser = new OrganizerDto { Name = "Club", Website = "not-a-url" };

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName.Contains("Website") && e.ErrorCode == "INVALID_URL");
    }

    // ─── EventUrl / ImageUrl ──────────────────────────────────────────────────

    [Theory]
    [InlineData("ftp://not-http.com")]
    [InlineData("just-plain-text")]
    [InlineData("http:/missing-slash.com")]
    public async Task Validate_InvalidEventUrl_FailsWithUrlError(string badUrl)
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.EventUrl = badUrl;

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "EventUrl" && e.ErrorCode == "INVALID_URL");
    }

    [Fact]
    public async Task Validate_EmptyEventUrl_Passes()
    {
        // Empty string is treated as "no URL provided" — allowed.
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.EventUrl = "";

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeTrue();
    }

    // ─── Schedule ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task Validate_NullSchedule_FailsWithNotNullError()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Schedule = null!;

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Schedule" && e.ErrorCode == "NOT_NULL");
    }

    [Fact]
    public async Task Validate_EndDateBeforeStartDate_FailsWithGreaterThanOrEqualError()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        DateTime now = DateTime.UtcNow;
        dto.Schedule = new BjjEventScheduleDto
        {
            Kind = ScheduleKind.FixedDates,
            StartDate = now.AddDays(5),
            EndDate = now.AddDays(1),   // before start
            Sessions = []
        };

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Schedule.EndDate" && e.ErrorCode == "GREATER_THAN_OR_EQUAL");
    }

    [Fact]
    public async Task Validate_ScheduleWithNullSessions_FailsWithNotNullError()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Schedule = new BjjEventScheduleDto
        {
            Kind = ScheduleKind.FixedDates,
            StartDate = DateTime.UtcNow.AddDays(1),
            EndDate = DateTime.UtcNow.AddDays(2),
            Sessions = null!
        };

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName.Contains("Sessions"));
    }

    [Fact]
    public async Task Validate_WeeklyRecurringWithEmptySessions_FailsWithRequiredError()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Schedule = new BjjEventScheduleDto
        {
            Kind = ScheduleKind.WeeklyRecurring,
            Sessions = []
        };

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName.Contains("Sessions"));
    }

    [Fact]
    public async Task Validate_SessionWithEndTimeBeforeStartTime_FailsWithGreaterThanError()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Schedule.Sessions =
        [
            new BjjEventSessionDto
            {
                Date = dto.Schedule.StartDate,
                StartTime = TimeSpan.FromHours(18),
                EndTime = TimeSpan.FromHours(10)   // before start
            }
        ];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName.Contains("EndTime") && e.ErrorCode == "GREATER_THAN");
    }

    [Fact]
    public async Task Validate_FixedDatesSessionWithoutDate_FailsValidation()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Schedule.Sessions =
        [
            new BjjEventSessionDto
            {
                Day = DayOfWeek.Saturday,   // weekly shape inside a fixed-dates schedule
                StartTime = TimeSpan.FromHours(10),
                EndTime = TimeSpan.FromHours(18)
            }
        ];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.ErrorCode == "SESSION_DATE_REQUIRED_FOR_FIXED_DATES");
    }

    [Fact]
    public async Task Validate_FixedDatesSessionOutsideDateRange_FailsValidation()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Schedule.Sessions =
        [
            new BjjEventSessionDto
            {
                Date = dto.Schedule.EndDate!.Value.AddDays(5),   // beyond end date
                StartTime = TimeSpan.FromHours(10),
                EndTime = TimeSpan.FromHours(18)
            }
        ];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.ErrorCode == "SESSION_DATE_OUT_OF_RANGE");
    }

    [Fact]
    public async Task Validate_WeeklyRecurringSessionWithDate_FailsValidation()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Schedule = new BjjEventScheduleDto
        {
            Kind = ScheduleKind.WeeklyRecurring,
            Sessions =
            [
                new BjjEventSessionDto
                {
                    Date = DateTime.UtcNow.AddDays(7),   // fixed-date shape inside a weekly schedule
                    StartTime = TimeSpan.FromHours(10),
                    EndTime = TimeSpan.FromHours(18)
                }
            ]
        };

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.ErrorCode == "SESSION_DAY_REQUIRED_FOR_WEEKLY");
    }

    [Fact]
    public async Task Validate_SessionReferencingUnknownEventType_FailsValidation()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();   // Types = [OpenMat]
        dto.Schedule.Sessions =
        [
            new BjjEventSessionDto
            {
                Date = dto.Schedule.StartDate,
                StartTime = TimeSpan.FromHours(10),
                EndTime = TimeSpan.FromHours(18),
                Types = [BjjEventType.Camp]   // not one of the event's types
            }
        ];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.ErrorCode == "SESSION_SCOPE_UNKNOWN_TYPE");
    }

    // ─── Types ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Validate_EmptyTypes_FailsWithRequiredError()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Types = [];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.ErrorCode == "EVENT_TYPES_REQUIRED");
    }

    [Fact]
    public async Task Validate_DuplicateTypes_FailsValidation()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Types = [BjjEventType.OpenMat, BjjEventType.OpenMat];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.ErrorCode == "EVENT_TYPES_DUPLICATED");
    }

    [Fact]
    public async Task Validate_MultipleDistinctTypes_Passes()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Types = [BjjEventType.OpenMat, BjjEventType.Seminar];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeTrue();
    }

    // ─── Pricing ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Validate_EmptyPricingOptions_FailsWithRequiredError()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.PricingOptions = [];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.ErrorCode == "PRICING_OPTIONS_REQUIRED");
    }

    [Fact]
    public async Task Validate_FreePricingWithNonZeroAmount_FailsValidation()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.PricingOptions =
        [
            new PricingModelDto
            {
                Type = PricingType.Free,
                Amount = 10m,           // must be 0 when Free
                Currency = null,
                DurationDays = null
            }
        ];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName.EndsWith("Amount") && e.ErrorCode == "MUST_BE_ZERO_WHEN_FREE");
    }

    [Fact]
    public async Task Validate_PaidPricingWithZeroAmount_FailsValidation()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.PricingOptions =
        [
            new PricingModelDto
            {
                Type = PricingType.FlatRate,
                Amount = 0m,           // must be > 0 for paid
                Currency = "EUR",
                DurationDays = 30
            }
        ];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName.EndsWith("Amount") && e.ErrorCode == "MUST_BE_POSITIVE_FOR_PAID");
    }

    [Fact]
    public async Task Validate_FlatRatePricingWithMissingDurationDays_FailsValidation()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.PricingOptions =
        [
            new PricingModelDto
            {
                Type = PricingType.FlatRate,
                Amount = 50m,
                Currency = "EUR",
                DurationDays = null    // required for FlatRate
            }
        ];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName.Contains("DurationDays") && e.ErrorCode == "CONDITIONAL_FIELD_REQUIRED");
    }

    [Fact]
    public async Task Validate_PaidPricingWithInvalidCurrency_FailsValidation()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.PricingOptions =
        [
            new PricingModelDto
            {
                Type = PricingType.PerSession,
                Amount = 20m,
                Currency = "XYZ",      // not a valid ISO 4217 code in the allowed set
                DurationDays = null
            }
        ];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName.Contains("Currency") && e.ErrorCode == "INVALID_FORMAT");
    }

    [Fact]
    public async Task Validate_ValidFlatRatePricing_Passes()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.PricingOptions =
        [
            new PricingModelDto
            {
                Type = PricingType.FlatRate,
                Amount = 50m,
                Currency = "EUR",
                DurationDays = 30
            }
        ];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task Validate_MultiplePricingOptions_Passes()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Types = [BjjEventType.Camp, BjjEventType.OpenMat];
        dto.PricingOptions =
        [
            new PricingModelDto
            {
                Type = PricingType.FlatRate,
                Label = "Full camp",
                Amount = 275m,
                Currency = "EUR",
                DurationDays = 3
            },
            new PricingModelDto
            {
                Type = PricingType.PerDay,
                Label = "Day pass",
                AppliesToTypes = [BjjEventType.OpenMat],
                Amount = 110m,
                Currency = "EUR"
            }
        ];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task Validate_PricingOptionReferencingUnknownEventType_FailsValidation()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();   // Types = [OpenMat]
        dto.PricingOptions =
        [
            new PricingModelDto
            {
                Type = PricingType.PerDay,
                AppliesToTypes = [BjjEventType.Camp],   // not one of the event's types
                Amount = 110m,
                Currency = "EUR"
            }
        ];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.ErrorCode == "PRICING_SCOPE_UNKNOWN_TYPE");
    }

    // ─── Location ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task Validate_NullLocation_FailsWithNotNullError()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Location = null!;

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Location" && e.ErrorCode == "NOT_NULL");
    }

    [Fact]
    public async Task Validate_LocationWithLatitudeOutOfRange_FailsValidation()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.Location.Coordinates.Coordinates = [dto.Location.Coordinates.Coordinates[0], 91.0];

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName.Contains("Latitude"));
    }

    // ─── SocialMedia ──────────────────────────────────────────────────────────

    [Fact]
    public async Task Validate_SocialMediaWithInvalidInstagramUrl_FailsWithUrlError()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.SocialMedia = new SocialMediaDto { Instagram = "not-a-url" };

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName.Contains("Instagram") && e.ErrorCode == "INVALID_URL");
    }

    [Fact]
    public async Task Validate_SocialMediaWithAllValidUrls_Passes()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto();
        dto.SocialMedia = new SocialMediaDto
        {
            Instagram = "https://instagram.com/club",
            Facebook = "https://facebook.com/club",
            X = "https://x.com/club",
            YouTube = "https://youtube.com/club"
        };

        ValidationResult result = await _validator.ValidateAsync(dto);

        result.IsValid.ShouldBeTrue();
    }
}
