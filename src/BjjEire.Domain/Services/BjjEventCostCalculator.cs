// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Entities.BjjEvents;
using BjjEire.Domain.Entities.Common;
using BjjEire.Domain.Enums;

namespace BjjEire.Domain.Services;

public enum CostUnit
{
    Free = 0,

    Total = 1,

    PerDay = 2,

    PerSession = 3
}

public sealed record CalculatedCost(
    string? Label,
    CostUnit Unit,
    decimal Amount,
    decimal Total,
    string Currency,
    IReadOnlyList<BjjEventType> AppliesToTypes);

public static class BjjEventCostCalculator
{
    private const string DefaultCurrency = "EUR";

    public static IReadOnlyList<CalculatedCost> Calculate(
        BjjEventSchedule? schedule,
        IEnumerable<PricingModel> pricingOptions)
    {
        ArgumentNullException.ThrowIfNull(pricingOptions);
        return [.. pricingOptions.Select(option => Resolve(schedule, option))];
    }

    private static CalculatedCost Resolve(BjjEventSchedule? schedule, PricingModel option)
    {
        string currency = option.Currency ?? DefaultCurrency;
        IReadOnlyList<BjjEventType> scope = option.AppliesToTypes ?? [];

        return option.Type switch
        {
            PricingType.Free =>
                new(option.Label, CostUnit.Free, 0m, 0m, currency, scope),

            PricingType.PerDay =>
                new(option.Label, CostUnit.PerDay, option.Amount,
                    option.Amount * EffectiveDays(schedule, option.DurationDays), currency, scope),

            PricingType.PerSession =>
                new(option.Label, CostUnit.PerSession, option.Amount,
                    option.Amount * MatchingSessionCount(schedule, option), currency, scope),

            _ =>
                new(option.Label, CostUnit.Total, option.Amount, option.Amount, currency, scope),
        };
    }

    private static int EffectiveDays(BjjEventSchedule? schedule, int? durationDays)
    {
        if (durationDays is > 0)
        {
            return durationDays.Value;
        }

        return schedule is { StartDate: { } start, EndDate: { } end } && end >= start
            ? (int)(end.Date - start.Date).TotalDays + 1
            : 1;
    }

    private static int MatchingSessionCount(BjjEventSchedule? schedule, PricingModel option)
    {
        if (schedule?.Sessions is not { Count: > 0 } sessions)
        {
            return 1;
        }

        if (option.AppliesToTypes is not { Count: > 0 } scope)
        {
            return sessions.Count;
        }

        // Untagged sessions belong to every event type, so they always count.
        return sessions.Count(s => s.Types is not { Count: > 0 } || s.Types.Any(scope.Contains));
    }
}
