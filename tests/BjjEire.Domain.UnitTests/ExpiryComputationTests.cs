// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Entities.BjjEvents;
using BjjEire.Domain.Entities.Competitions;

namespace BjjEire.Domain.UnitTests;

// Verifies the ExpiresAt computation rules on entities that opt into Mongo TTL.
// The rule: ExpiresAt = end-date + grace, OR null if no end date is known.
[Trait("Category", "Domain")]
[Trait("Category", "Unit")]
public sealed class ExpiryComputationTests
{
    [Fact]
    public void BjjEvent_ScheduleEndDateSet_ComputesExpiryGracePastEnd()
    {
        DateTime end = new(2027, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        BjjEvent evt = new()
        {
            Schedule = new BjjEventSchedule { EndDate = end }
        };

        DateTime? expiresAt = evt.ComputeExpiresAt();

        expiresAt.ShouldNotBeNull();
        expiresAt.Value.ShouldBe(end + BjjEvent.ExpiryGrace);
    }

    [Fact]
    public void BjjEvent_ScheduleEndDateNull_ComputesNull()
    {
        BjjEvent evt = new()
        {
            Schedule = new BjjEventSchedule { EndDate = null }
        };

        DateTime? expiresAt = evt.ComputeExpiresAt();

        expiresAt.ShouldBeNull();
    }

    [Fact]
    public void Competition_EndDateSet_ComputesExpiryGracePastEnd()
    {
        DateTime end = new(2027, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        Competition comp = new() { EndDate = end };

        DateTime? expiresAt = comp.ComputeExpiresAt();

        expiresAt.ShouldNotBeNull();
        expiresAt.Value.ShouldBe(end + Competition.ExpiryGrace);
    }

    [Fact]
    public void Competition_EndDateNull_ComputesNull()
    {
        Competition comp = new() { EndDate = null };

        DateTime? expiresAt = comp.ComputeExpiresAt();

        expiresAt.ShouldBeNull();
    }

    [Fact]
    public void BjjEvent_ImplementsIExpiringEntity()
    {
        // Guards against accidental removal of the interface — MongoRepository
        // relies on the IExpiringEntity hook to stamp ExpiresAt at write time.
        BjjEvent evt = new() { Schedule = new BjjEventSchedule() };
        (evt is IExpiringEntity).ShouldBeTrue();
    }

    [Fact]
    public void Competition_ImplementsIExpiringEntity()
    {
        Competition comp = new();
        (comp is IExpiringEntity).ShouldBeTrue();
    }
}
