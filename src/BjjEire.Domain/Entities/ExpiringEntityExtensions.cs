// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

namespace BjjEire.Domain.Entities;

public static class ExpiringEntityExtensions
{
    public static void StampExpiry(this BaseEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (entity is IExpiringEntity expiring)
            expiring.ExpiresAt = expiring.ComputeExpiresAt();
    }
}
