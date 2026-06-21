// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

namespace BjjEire.Domain.Entities;

// Marker for entities that auto-expire via a TTL index. The repository stamps
// ExpiresAt on insert and update by calling ComputeExpiresAt().
public interface IExpiringEntity
{
    DateTime? ExpiresAt { get; set; }

    DateTime? ComputeExpiresAt();
}
