// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Enums;

namespace BjjEire.Domain.Entities.BjjEvents;

public class BjjEventSchedule
{
    [BsonElement("kind")]
    public ScheduleKind Kind { get; set; }

    [BsonElement("startDate")]
    public DateTime? StartDate { get; set; }

    [BsonElement("endDate")]
    public DateTime? EndDate { get; set; }

    [BsonElement("sessions")]
    public List<BjjEventSession> Sessions { get; init; } = [];
}
