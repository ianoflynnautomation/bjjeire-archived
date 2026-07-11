// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Entities.BjjEvents;
using BjjEire.Domain.Entities.Common;
using BjjEire.Domain.Enums;
using BjjEire.Domain.Services;

namespace BjjEire.Domain.UnitTests;

// Verifies the pricing-option resolution rules:
//   Free      -> 0
//   FlatRate  -> amount as-is
//   PerDay    -> amount x durationDays (or schedule span, or 1)
//   PerSession-> amount x sessions in scope (untagged sessions count for every scope)
[Trait("Category", "Domain")]
[Trait("Category", "Unit")]
public sealed class BjjEventCostCalculatorTests
{
    private static BjjEventSchedule ThreeDayCamp(params BjjEventSession[] sessions) => new()
    {
        Kind = ScheduleKind.FixedDates,
        StartDate = new DateTime(2026, 7, 25, 0, 0, 0, DateTimeKind.Utc),
        EndDate = new DateTime(2026, 7, 27, 0, 0, 0, DateTimeKind.Utc),
        Sessions = [.. sessions]
    };

    private static BjjEventSession Session(int day, params BjjEventType[] types) => new()
    {
        Date = new DateTime(2026, 7, 24 + day, 0, 0, 0, DateTimeKind.Utc),
        StartTime = TimeSpan.FromHours(10),
        EndTime = TimeSpan.FromHours(16),
        Types = types.Length > 0 ? [.. types] : null
    };

    [Fact]
    public void Calculate_FreeOption_ReturnsZeroTotal()
    {
        IReadOnlyList<CalculatedCost> costs = BjjEventCostCalculator.Calculate(
            ThreeDayCamp(), [new PricingModel { Type = PricingType.Free, Amount = 0m, Currency = null }]);

        CalculatedCost cost = costs.ShouldHaveSingleItem();
        cost.Unit.ShouldBe(CostUnit.Free);
        cost.Total.ShouldBe(0m);
        cost.Currency.ShouldBe("EUR");
    }

    [Fact]
    public void Calculate_FlatRateOption_ReturnsAmountAsTotal()
    {
        IReadOnlyList<CalculatedCost> costs = BjjEventCostCalculator.Calculate(
            ThreeDayCamp(), [new PricingModel { Type = PricingType.FlatRate, Amount = 275m, DurationDays = 3 }]);

        CalculatedCost cost = costs.ShouldHaveSingleItem();
        cost.Unit.ShouldBe(CostUnit.Total);
        cost.Total.ShouldBe(275m);
    }

    [Fact]
    public void Calculate_PerDayWithExplicitDuration_MultipliesByDuration()
    {
        IReadOnlyList<CalculatedCost> costs = BjjEventCostCalculator.Calculate(
            ThreeDayCamp(), [new PricingModel { Type = PricingType.PerDay, Amount = 100m, DurationDays = 2 }]);

        costs[0].Total.ShouldBe(200m);
        costs[0].Unit.ShouldBe(CostUnit.PerDay);
    }

    [Fact]
    public void Calculate_PerDayWithoutDuration_UsesScheduleSpanInclusive()
    {
        IReadOnlyList<CalculatedCost> costs = BjjEventCostCalculator.Calculate(
            ThreeDayCamp(), [new PricingModel { Type = PricingType.PerDay, Amount = 100m }]);

        costs[0].Total.ShouldBe(300m);   // 25th–27th inclusive = 3 days
    }

    [Fact]
    public void Calculate_PerDayWithoutDurationOrDates_DefaultsToOneDay()
    {
        IReadOnlyList<CalculatedCost> costs = BjjEventCostCalculator.Calculate(
            null, [new PricingModel { Type = PricingType.PerDay, Amount = 100m }]);

        costs[0].Total.ShouldBe(100m);
    }

    [Fact]
    public void Calculate_PerSessionUnscoped_CountsAllSessions()
    {
        BjjEventSchedule schedule = ThreeDayCamp(Session(1), Session(2), Session(3));

        IReadOnlyList<CalculatedCost> costs = BjjEventCostCalculator.Calculate(
            schedule, [new PricingModel { Type = PricingType.PerSession, Amount = 20m }]);

        costs[0].Total.ShouldBe(60m);
        costs[0].Unit.ShouldBe(CostUnit.PerSession);
    }

    [Fact]
    public void Calculate_PerSessionScopedToType_CountsOnlyMatchingSessions()
    {
        BjjEventSchedule schedule = ThreeDayCamp(
            Session(1, BjjEventType.Camp),
            Session(2, BjjEventType.Camp),
            Session(3, BjjEventType.OpenMat));

        IReadOnlyList<CalculatedCost> costs = BjjEventCostCalculator.Calculate(
            schedule,
            [new PricingModel { Type = PricingType.PerSession, Amount = 20m, AppliesToTypes = [BjjEventType.OpenMat] }]);

        costs[0].Total.ShouldBe(20m);
    }

    [Fact]
    public void Calculate_PerSessionScoped_UntaggedSessionsAlwaysCount()
    {
        BjjEventSchedule schedule = ThreeDayCamp(
            Session(1),                          // untagged -> belongs to every type
            Session(2, BjjEventType.Camp));

        IReadOnlyList<CalculatedCost> costs = BjjEventCostCalculator.Calculate(
            schedule,
            [new PricingModel { Type = PricingType.PerSession, Amount = 20m, AppliesToTypes = [BjjEventType.OpenMat] }]);

        costs[0].Total.ShouldBe(20m);
    }

    [Fact]
    public void Calculate_MultipleOptions_ReturnsOneResolvedCostPerOption()
    {
        BjjEventSchedule schedule = ThreeDayCamp(Session(1, BjjEventType.Camp), Session(3, BjjEventType.OpenMat));

        IReadOnlyList<CalculatedCost> costs = BjjEventCostCalculator.Calculate(
            schedule,
            [
                new PricingModel { Type = PricingType.FlatRate, Label = "Full camp", Amount = 275m, DurationDays = 3 },
                new PricingModel { Type = PricingType.PerDay, Label = "Day pass", Amount = 110m, DurationDays = 1, AppliesToTypes = [BjjEventType.OpenMat] }
            ]);

        costs.Count.ShouldBe(2);
        costs[0].Label.ShouldBe("Full camp");
        costs[0].Total.ShouldBe(275m);
        costs[1].Label.ShouldBe("Day pass");
        costs[1].Total.ShouldBe(110m);
        costs[1].AppliesToTypes.ShouldBe([BjjEventType.OpenMat]);
    }
}
