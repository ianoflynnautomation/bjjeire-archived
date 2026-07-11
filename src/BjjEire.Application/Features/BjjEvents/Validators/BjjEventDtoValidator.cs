// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.


using BjjEire.Application.Common.DTOs;
using BjjEire.Application.Common.Extensions;
using BjjEire.Application.Features.BjjEvents.DTOs;

using MongoDB.Bson;

namespace BjjEire.Application.Features.BjjEvents.Validators;

public class BjjEventDtoValidator : AbstractValidator<BjjEventDto>
{
    public BjjEventDtoValidator(IValidator<OrganizerDto> organizerDtoValidator,
                                IValidator<SocialMediaDto> socialMediaDtoValidator,
                                IValidator<BjjEventScheduleDto> bjjEventScheduleDtoValidator,
                                IValidator<PricingModelDto> pricingModelDtoValidator,
                                IValidator<LocationDto> locationDtoValidator)
    {

        _ = RuleFor(x => x.Id)
            .Must(id => ObjectId.TryParse(id, out _))
            .WithMessage("The provided ID is not in a valid format.");

        _ = RuleFor(x => x.Name)
            .ApplyRequiredString("Event Name", 100);

        _ = RuleFor(x => x.Description!)
            .ApplyMaxLengthValidator("Description", 200);

        _ = RuleFor(x => x.Types)
            .NotEmpty()
            .WithName("Event Types")
            .WithMessage("At least one Event Type is required.")
            .WithErrorCode("EVENT_TYPES_REQUIRED");

        _ = RuleFor(x => x.Types)
            .Must(types => types is null || types.Distinct().Count() == types.Count)
            .WithName("Event Types")
            .WithMessage("Event Types must not contain duplicates.")
            .WithErrorCode("EVENT_TYPES_DUPLICATED");

        _ = RuleForEach(x => x.Types)
            .IsInEnum()
            .WithName("Event Type")
            .WithMessage(ValidationMessages.Invalid.Message)
            .WithErrorCode(ValidationMessages.Invalid.ErrorCode);

        _ = RuleFor(x => x.Organiser)
            .ApplyNotNullValidator("Organiser")
            .SetValidator(organizerDtoValidator);

        _ = RuleFor(x => x.Status)
            .ApplyEnumValidator("Event Status");

        _ = RuleFor(x => x.StatusReason!)
            .ApplyMaxLengthValidator("Status Reason", 100);

        _ = RuleFor(x => x.SocialMedia)
            .ApplyNotNullValidator("Social Media")
            .SetValidator(socialMediaDtoValidator);

        _ = RuleFor(x => x.County)
            .ApplyEnumValidator("County");

        _ = RuleFor(x => x.Location)
            .ApplyNotNullValidator("Location")
            .SetValidator(locationDtoValidator);

        _ = RuleFor(x => x.Schedule)
            .ApplyNotNullValidator("Schedule")
            .SetValidator(bjjEventScheduleDtoValidator);

        _ = RuleFor(x => x.PricingOptions)
            .NotEmpty()
            .WithName("Pricing Options")
            .WithMessage("At least one Pricing Option is required.")
            .WithErrorCode("PRICING_OPTIONS_REQUIRED");

        _ = RuleFor(x => x.PricingOptions)
            .ApplyNoNullEntriesValidator<BjjEventDto, List<PricingModelDto>, PricingModelDto>("Pricing Options");

        _ = RuleForEach(x => x.PricingOptions)
            .SetValidator(pricingModelDtoValidator);

        _ = RuleFor(x => x)
            .Must(dto => dto.PricingOptions?.All(p =>
                p?.AppliesToTypes is null
                || p.AppliesToTypes.All(t => dto.Types?.Contains(t) ?? false)) ?? true)
            .WithName("Pricing Options")
            .WithMessage("Pricing Options may only reference the event's own types.")
            .WithErrorCode("PRICING_SCOPE_UNKNOWN_TYPE");

        _ = RuleFor(x => x)
            .Must(dto => dto.Schedule?.Sessions?.All(s =>
                s?.Types is null
                || s.Types.All(t => dto.Types?.Contains(t) ?? false)) ?? true)
            .WithName("Schedule Sessions")
            .WithMessage("Schedule sessions may only reference the event's own types.")
            .WithErrorCode("SESSION_SCOPE_UNKNOWN_TYPE");

        _ = RuleFor(x => x.EventUrl)
            .ApplyUrlValidator("Event URL");

        _ = RuleFor(x => x.ImageUrl)
            .ApplyUrlValidator("Image URL");
    }
}
