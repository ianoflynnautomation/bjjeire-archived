// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Entities.Common;
using BjjEire.Domain.Enums;

namespace BjjEire.Application.Features.BjjEvents.DTOs;

public class PricingModelDto
{
    public PricingType Type { get; set; }

    public string? Label { get; set; }

    public List<BjjEventType>? AppliesToTypes { get; set; }

    public decimal Amount { get; set; }

    public int? DurationDays { get; set; }

    public string? Currency { get; set; } = "EUR";
}

public class PricingModelMapping : Profile
{
    public PricingModelMapping()
    {
        _ = CreateMap<PricingModel, PricingModelDto>()
            .ForMember(dest => dest.AppliesToTypes, mo => mo.AllowNull());
        _ = CreateMap<PricingModelDto, PricingModel>()
            .ForMember(dest => dest.AppliesToTypes, mo => mo.AllowNull());
    }
}
