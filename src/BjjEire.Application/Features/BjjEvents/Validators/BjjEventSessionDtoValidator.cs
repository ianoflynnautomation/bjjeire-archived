// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Extensions;
using BjjEire.Application.Features.BjjEvents.DTOs;

namespace BjjEire.Application.Features.BjjEvents.Validators;

public class BjjEventSessionDtoValidator : AbstractValidator<BjjEventSessionDto>
{
    public BjjEventSessionDtoValidator()
    {
        _ = RuleFor(x => x.Day!.Value)
            .ApplyEnumValidator("Session Day")
            .When(x => x.Day.HasValue);

        _ = RuleFor(x => x.EndTime)
            .ApplyGreaterThanValidator(x => x.StartTime, "End Time", "Start Time");

        _ = RuleFor(x => x.Title!)
            .ApplyMaxLengthValidator("Session Title", 100);

        _ = RuleForEach(x => x.Types)
            .IsInEnum()
            .WithName("Session Type")
            .WithMessage(ValidationMessages.Invalid.Message)
            .WithErrorCode(ValidationMessages.Invalid.ErrorCode);
    }
}
