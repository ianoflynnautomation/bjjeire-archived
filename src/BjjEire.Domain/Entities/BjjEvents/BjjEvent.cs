// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.


using BjjEire.Domain.Entities.Common;
using BjjEire.Domain.Enums;

namespace BjjEire.Domain.Entities.BjjEvents;

public class BjjEvent : BaseEntity, IExpiringEntity
{
    // Grace period kept past the event's end date before Mongo's TTL monitor
    // hard-deletes the document. Preserves audit / historical-search semantics.
    public static readonly TimeSpan ExpiryGrace = TimeSpan.FromDays(365 * 2);

    [BsonElement("expiresAt")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime? ExpiresAt { get; set; }

    public DateTime? ComputeExpiresAt() =>
        Schedule?.EndDate is { } end ? end.Add(ExpiryGrace) : null;

    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("description")]
    public string? Description { get; set; } = string.Empty;

    [BsonElement("types")]
    [BsonRepresentation(BsonType.String)]
    public List<BjjEventType> Types { get; set; } = [];

    [BsonElement("organiser")]
    public Organizer Organiser { get; set; } = new();

    [BsonElement("status")]
    public EventStatus Status { get; set; }

    [BsonElement("statusReason")]
    public string? StatusReason { get; set; }

    [BsonElement("socialMedia")]
    public SocialMedia SocialMedia { get; set; } = new();

    [BsonElement("county")]
    public County County { get; set; }

    [BsonElement("location")]
    public Location Location { get; set; } = new();

    [BsonElement("schedule")]
    public BjjEventSchedule Schedule { get; set; } = null!;

    [BsonElement("pricingOptions")]
    public List<PricingModel> PricingOptions { get; set; } = [];

    [BsonElement("eventUrl")]
    public string EventUrl { get; set; } = string.Empty;

    [BsonElement("imageUrl")]
    public string ImageUrl { get; set; } = string.Empty;

    [BsonElement("isActive")]
    public bool IsActive { get; set; } = true;
}
