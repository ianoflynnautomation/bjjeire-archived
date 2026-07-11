// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.


using BjjEire.Domain.Entities.BjjEvents;
using BjjEire.Domain.Enums;

namespace BjjEire.Application.Features.BjjEvents.DTOs;

public class BjjEventSessionDto
{
    public DateTime? Date { get; set; }

    public DayOfWeek? Day { get; set; }

    public TimeSpan StartTime { get; set; }

    public TimeSpan EndTime { get; set; }

    public string? Title { get; set; }

    public List<BjjEventType>? Types { get; set; }
}

public class BjjEventSessionMapping : Profile
{
    public BjjEventSessionMapping()
    {
        _ = CreateMap<BjjEventSession, BjjEventSessionDto>()
            .ForMember(dest => dest.Types, mo => mo.AllowNull());
        _ = CreateMap<BjjEventSessionDto, BjjEventSession>()
            .ForMember(dest => dest.Types, mo => mo.AllowNull());
    }
}
