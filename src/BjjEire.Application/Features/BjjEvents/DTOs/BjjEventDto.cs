// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common;
using BjjEire.Application.Common.DTOs;
using BjjEire.Domain.Entities.BjjEvents;
using BjjEire.Domain.Enums;

namespace BjjEire.Application.Features.BjjEvents.DTOs;

public class BjjEventDto : BaseApiEntityModel
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; } = string.Empty;

    public List<BjjEventType> Types { get; set; } = [];

    public OrganizerDto Organiser { get; set; } = new();

    public EventStatus Status { get; init; }

    public string? StatusReason { get; set; }

    public SocialMediaDto SocialMedia { get; set; } = new();

    public County County { get; init; }

    public LocationDto Location { get; set; } = new();

    public BjjEventScheduleDto Schedule { get; set; } = null!;

    public List<PricingModelDto> PricingOptions { get; set; } = [];

    public string EventUrl { get; set; } = string.Empty;

    public string ImageUrl { get; set; } = string.Empty;

}

public class BjjEventMapping : Profile
{
    public BjjEventMapping()
    {
        _ = CreateMap<BjjEvent, BjjEventDto>()
          .ForMember(dest => dest.CreatedOnUtc, mo => mo.Ignore())
          .ForMember(dest => dest.UpdatedOnUtc, mo => mo.Ignore());
        _ = CreateMap<BjjEventDto, BjjEvent>()
            .ForMember(dest => dest.CreatedOnUtc, mo => mo.Ignore())
            .ForMember(dest => dest.UpdatedOnUtc, mo => mo.Ignore());
    }
}
