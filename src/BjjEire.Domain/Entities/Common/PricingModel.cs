// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Enums;

namespace BjjEire.Domain.Entities.Common;

public class PricingModel
{
    [BsonElement("type")]
    public PricingType Type { get; set; }

    [BsonElement("label")]
    public string? Label { get; set; }

    // Which of the event's types this option covers; null/empty = the whole event.
    [BsonElement("appliesToTypes")]
    [BsonRepresentation(BsonType.String)]
    public List<BjjEventType>? AppliesToTypes { get; set; }

    [BsonElement("amount")]
    public decimal Amount { get; set; }

    [BsonElement("durationDays")]
    public int? DurationDays { get; set; }

    [BsonElement("currency")]
    public string? Currency { get; set; } = "EUR";
}
