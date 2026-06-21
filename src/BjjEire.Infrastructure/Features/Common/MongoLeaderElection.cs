// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Interfaces;

namespace BjjEire.Infrastructure.Features.Common;

// Mongo-backed lease lock. Acquire = upsert a doc keyed by lockName whose
// leaseUntil is either expired or matches the same holder. If a foreign
// active lease exists, the upsert collides on _id and we fail acquisition.
public sealed class MongoLeaderElection : ILeaderElection
{
    internal const string CollectionName = "DeactivationLocks";

    private readonly IMongoCollection<DeactivationLock> _collection;
    private readonly TimeProvider _timeProvider;
    private readonly string _identity;

    public MongoLeaderElection(IMongoDatabase database, TimeProvider timeProvider)
        : this(database, timeProvider, identity: null)
    {
    }

    // Identity override is used by tests so two instances can simulate two
    // distinct replicas racing for the same lock. In production the identity
    // defaults to the pod hostname / machine name.
    internal MongoLeaderElection(IMongoDatabase database, TimeProvider timeProvider, string? identity)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _collection = database.GetCollection<DeactivationLock>(CollectionName);
        _timeProvider = timeProvider;
        _identity = identity
            ?? Environment.GetEnvironmentVariable("HOSTNAME")
            ?? Environment.MachineName;
    }

    public async Task<bool> TryAcquireAsync(string lockName, TimeSpan leaseDuration, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(lockName);
        if (leaseDuration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(leaseDuration), "Lease duration must be positive.");

        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        DateTime newLeaseUntil = now + leaseDuration;

        FilterDefinition<DeactivationLock> filter = Builders<DeactivationLock>.Filter.And(
            Builders<DeactivationLock>.Filter.Eq(l => l.Id, lockName),
            Builders<DeactivationLock>.Filter.Or(
                Builders<DeactivationLock>.Filter.Lt(l => l.LeaseUntil, now),
                Builders<DeactivationLock>.Filter.Eq(l => l.Holder, _identity)));

        UpdateDefinition<DeactivationLock> update = Builders<DeactivationLock>.Update
            .SetOnInsert(l => l.Id, lockName)
            .Set(l => l.Holder, _identity)
            .Set(l => l.LeaseUntil, newLeaseUntil);

        FindOneAndUpdateOptions<DeactivationLock> options = new()
        {
            IsUpsert = true,
            ReturnDocument = ReturnDocument.After
        };

        try
        {
            DeactivationLock? result = await _collection.FindOneAndUpdateAsync(filter, update, options, cancellationToken);
            return result?.Holder == _identity;
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            // Another holder has an active lease — upsert collided on _id.
            return false;
        }
        catch (MongoCommandException ex) when (ex.Code == 11000)
        {
            return false;
        }
    }
}
