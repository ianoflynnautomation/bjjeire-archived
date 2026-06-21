// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Infrastructure.Features.Common;

using Microsoft.Extensions.DependencyInjection;

using MongoDB.Driver;

namespace BjjEire.Application.IntegrationTests.Infrastructure;

// Real-Mongo integration tests for MongoLeaderElection. Two instances simulate
// two replicas racing for the same lock; verifies only one wins, lease expiry
// hands ownership to a waiting replica, and re-acquisition by the same holder
// renews the lease without contention.
[Collection(GymApplicationCollection.Name)]
[Trait("Feature", "LeaderElection")]
[Trait("Category", "Integration")]
public sealed class LeaderElectionIntegrationTests : IAsyncLifetime
{
    private const string LockName = "test-lock";
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(5);

    private readonly IServiceScope _scope;
    private readonly IMongoDatabase _database;
    private readonly IMongoCollection<DeactivationLock> _locks;

    public LeaderElectionIntegrationTests(CustomApiFactory apiFactory)
    {
        _scope = apiFactory.Services.CreateScope();
        _database = _scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
        _locks = _database.GetCollection<DeactivationLock>(MongoLeaderElection.CollectionName);
    }

    public async ValueTask InitializeAsync() =>
        await _locks.DeleteManyAsync(Builders<DeactivationLock>.Filter.Empty).ConfigureAwait(false);

    public ValueTask DisposeAsync()
    {
        _scope.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task FirstAcquirer_WinsLock()
    {
        FakeTimeProvider time = new(DateTimeOffset.UtcNow);
        MongoLeaderElection sut = new(_database, time, identity: "pod-A");

        bool acquired = await sut.TryAcquireAsync(LockName, Lease);

        acquired.ShouldBeTrue();
    }

    [Fact]
    public async Task SecondAcquirer_OnActiveLease_IsBlocked()
    {
        FakeTimeProvider time = new(DateTimeOffset.UtcNow);
        MongoLeaderElection podA = new(_database, time, identity: "pod-A");
        MongoLeaderElection podB = new(_database, time, identity: "pod-B");

        bool aWon = await podA.TryAcquireAsync(LockName, Lease);
        bool bWon = await podB.TryAcquireAsync(LockName, Lease);

        aWon.ShouldBeTrue();
        bWon.ShouldBeFalse();
    }

    [Fact]
    public async Task SecondAcquirer_AfterLeaseExpires_TakesOver()
    {
        FakeTimeProvider time = new(DateTimeOffset.UtcNow);
        MongoLeaderElection podA = new(_database, time, identity: "pod-A");
        MongoLeaderElection podB = new(_database, time, identity: "pod-B");

        _ = await podA.TryAcquireAsync(LockName, Lease);

        // Advance past pod-A's lease window.
        time.Advance(Lease + TimeSpan.FromSeconds(1));

        bool bWon = await podB.TryAcquireAsync(LockName, Lease);

        bWon.ShouldBeTrue();

        DeactivationLock current = await _locks.Find(l => l.Id == LockName).FirstAsync();
        current.Holder.ShouldBe("pod-B");
    }

    [Fact]
    public async Task SameHolder_CanRenewLeaseBeforeExpiry()
    {
        FakeTimeProvider time = new(DateTimeOffset.UtcNow);
        MongoLeaderElection podA = new(_database, time, identity: "pod-A");

        bool first = await podA.TryAcquireAsync(LockName, Lease);
        time.Advance(TimeSpan.FromMinutes(1));
        bool renewed = await podA.TryAcquireAsync(LockName, Lease);

        first.ShouldBeTrue();
        renewed.ShouldBeTrue();

        DeactivationLock current = await _locks.Find(l => l.Id == LockName).FirstAsync();
        current.Holder.ShouldBe("pod-A");
        // Mongo stores DateTime at millisecond precision; allow 1ms tolerance.
        DateTime expected = time.GetUtcNow().UtcDateTime + Lease;
        Math.Abs((current.LeaseUntil - expected).TotalMilliseconds).ShouldBeLessThanOrEqualTo(1);
    }

    [Fact]
    public async Task EmptyLockName_ThrowsArgumentException()
    {
        FakeTimeProvider time = new(DateTimeOffset.UtcNow);
        MongoLeaderElection sut = new(_database, time, identity: "pod-A");

        await Should.ThrowAsync<ArgumentException>(() =>
            sut.TryAcquireAsync(string.Empty, Lease));
    }

    [Fact]
    public async Task NonPositiveLease_ThrowsArgumentOutOfRangeException()
    {
        FakeTimeProvider time = new(DateTimeOffset.UtcNow);
        MongoLeaderElection sut = new(_database, time, identity: "pod-A");

        await Should.ThrowAsync<ArgumentOutOfRangeException>(() =>
            sut.TryAcquireAsync(LockName, TimeSpan.Zero));
    }

    // Minimal stand-in for Microsoft.Extensions.Time.Testing.FakeTimeProvider
    // (not in this repo's package set). Matches the pattern used in
    // PeriodicEntityDeactivatorTests.FixedTimeProvider.
    private sealed class FakeTimeProvider(DateTimeOffset initial) : TimeProvider
    {
        private DateTimeOffset _now = initial;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan delta) => _now = _now.Add(delta);
    }
}
