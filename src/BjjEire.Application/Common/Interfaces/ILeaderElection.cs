// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

namespace BjjEire.Application.Common.Interfaces;

// Abstracts the leader-election primitive used by periodic background services
// to ensure only one replica runs a sweep at a time. Implementations are
// expected to be safe under concurrent calls from multiple replicas.
public interface ILeaderElection
{
    // Returns true if the caller is the leader for `lockName` for at least
    // `leaseDuration` from now. Returns false if another holder owns the lock.
    Task<bool> TryAcquireAsync(string lockName, TimeSpan leaseDuration, CancellationToken cancellationToken = default);
}
