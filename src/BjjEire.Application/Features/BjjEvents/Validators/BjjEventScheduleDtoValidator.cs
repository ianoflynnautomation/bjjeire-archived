// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.


using BjjEire.Application.Common.Extensions;
using BjjEire.Application.Features.BjjEvents.DTOs;
using BjjEire.Domain.Enums;

namespace BjjEire.Application.Features.BjjEvents.Validators;

public class BjjEventScheduleDtoValidator : AbstractValidator<BjjEventScheduleDto>
{
    public BjjEventScheduleDtoValidator()
    {
        _ = RuleFor(x => x.Kind)
            .ApplyEnumValidator("Schedule Kind");

        _ = RuleFor(x => x.EndDate)
                .ApplyGreaterThanOrEqualValidator(x => x.StartDate, "End Date", "Start Date")
                .When(x => x.StartDate.HasValue && x.EndDate.HasValue);

        _ = RuleFor(x => x.Sessions)
            .ApplyNotNullValidator("Sessions");

        _ = RuleFor(x => x.Sessions)
            .ApplyNoNullEntriesValidator<BjjEventScheduleDto, List<BjjEventSessionDto>, BjjEventSessionDto>("Sessions");

        _ = RuleForEach(x => x.Sessions)
            .SetValidator(new BjjEventSessionDtoValidator());

        _ = When(x => x.Kind == ScheduleKind.FixedDates, () =>
        {
            _ = RuleFor(x => x.StartDate)
                .ApplyConditionalRequiredValidator("Start Date", "the schedule has fixed dates");

            _ = RuleFor(x => x.EndDate)
                .ApplyConditionalRequiredValidator("End Date", "the schedule has fixed dates");

            _ = RuleFor(x => x.Sessions)
                .Must(sessions => sessions?.All(s => s is { Date: not null, Day: null }) ?? true)
                .WithName("Sessions")
                .WithMessage("Fixed-date sessions must set Date and must not set Day.")
                .WithErrorCode("SESSION_DATE_REQUIRED_FOR_FIXED_DATES");

            _ = RuleFor(x => x)
                .Must(x => x.Sessions?.All(s =>
                    s.Date is null
                    || ((x.StartDate is not { } start || s.Date.Value.Date >= start.Date)
                        && (x.EndDate is not { } end || s.Date.Value.Date <= end.Date))) ?? true)
                .WithName("Sessions")
                .WithMessage("Session dates must fall within the schedule's start and end dates.")
                .WithErrorCode("SESSION_DATE_OUT_OF_RANGE");
        });

        _ = When(x => x.Kind == ScheduleKind.WeeklyRecurring, () =>
        {
            _ = RuleFor(x => x.Sessions)
                .NotEmpty()
                .WithName("Sessions")
                .WithMessage(ValidationMessages.Required.Message)
                .WithErrorCode(ValidationMessages.Required.ErrorCode);

            _ = RuleFor(x => x.Sessions)
                .Must(sessions => sessions?.All(s => s is { Day: not null, Date: null }) ?? true)
                .WithName("Sessions")
                .WithMessage("Weekly recurring sessions must set Day and must not set Date.")
                .WithErrorCode("SESSION_DAY_REQUIRED_FOR_WEEKLY");
        });
    }
}
