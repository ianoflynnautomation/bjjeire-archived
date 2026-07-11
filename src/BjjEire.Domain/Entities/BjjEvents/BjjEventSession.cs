// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Enums;

namespace BjjEire.Domain.Entities.BjjEvents;

public class BjjEventSession
{
    [BsonElement("date")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime? Date { get; set; }

    [BsonElement("day")]
    public DayOfWeek? Day { get; set; }

    [BsonElement("startTime")]
    public TimeSpan StartTime { get; set; }

    [BsonElement("endTime")]
    public TimeSpan EndTime { get; set; }

    [BsonElement("title")]
    public string? Title { get; set; }

    [BsonElement("types")]
    [BsonRepresentation(BsonType.String)]
    public List<BjjEventType>? Types { get; set; }
}
