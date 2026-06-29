// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Enums;

namespace BjjEire.Domain.Entities.Auditing;

public sealed class AuditLogEntry : ParentEntity
{
    public AuditAction Action { get; set; }

    public string EntityType { get; set; } = string.Empty;

    public string? EntityId { get; set; }

    public IReadOnlyList<string>? EntityIds { get; set; }

    public long AffectedCount { get; set; }

    public string Actor { get; set; } = "system";

    public string? CorrelationId { get; set; }

    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime TimestampUtc { get; set; }
}
