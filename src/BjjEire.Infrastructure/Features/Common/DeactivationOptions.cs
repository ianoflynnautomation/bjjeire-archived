// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Entities;

namespace BjjEire.Infrastructure.Features.Common;

public sealed class DeactivationOptions<TEntity> where TEntity : BaseEntity
{
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(24);

    public TimeSpan InitialDelay { get; set; } = TimeSpan.FromSeconds(30);

    // How long a leader holds the lock for one sweep. Should be ≥ expected sweep
    // time so a healthy leader doesn't release mid-sweep, and ≤ Interval so a
    // dead leader's lock expires before the next tick.
    public TimeSpan LeaseDuration { get; set; } = TimeSpan.FromMinutes(10);
}
