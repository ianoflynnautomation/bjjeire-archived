// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Entities;
using BjjEire.Domain.Entities.BjjEvents;
using BjjEire.Domain.Entities.Competitions;
using BjjEire.Domain.Entities.Gyms;
using BjjEire.Domain.Entities.Stores;

namespace BjjEire.Seeder.UnitTests;

/// <summary>
/// Pins the contract between the data-test dataset and the acceptance suite
/// (bjjeire-tests), which asserts these fixtures by value. Relative date
/// tokens resolve at seed time and every environment is seeded immediately
/// before the suite runs, so these invariants must hold at load time for the
/// suite's date-relative scenarios to stay meaningful.
/// </summary>
public sealed class TestDatasetContractTests
{
    private const string AcceptanceIdPrefix = "acce77";
    private const string FinishedEventName = "Winter Solstice Open Mat";
    private const string FinishedCompetitionSlug = "kerry-coast-open-mat";

    // Fixtures the acceptance suite expects in published listings must stay
    // listed for at least this long after seeding, so a suite that starts
    // shortly after the seeder finishes never races fixture expiry.
    private static readonly TimeSpan MinListingLifetime = TimeSpan.FromDays(1);

    // Past fixtures prove date-based exclusion; they must sit far inside the
    // TTL horizon (EndDate + ExpiryGrace) or the exclusion tests pass
    // vacuously against a purged document instead of a filtered one.
    private static readonly TimeSpan MinTtlHeadroom = TimeSpan.FromDays(300);

    private static string DataTestDir => Path.Combine(AppContext.BaseDirectory, CollectionRunner.TestDataDir);

    [Fact]
    public async Task AllFixtures_UseNamespacedUniqueIds()
    {
        List<string> ids =
        [
            .. (await LoadCollectionAsync<Gym>("gyms")).Select(gym => gym.Id),
            .. (await LoadCollectionAsync<BjjEvent>("bjj-events")).Select(bjjEvent => bjjEvent.Id),
            .. (await LoadCollectionAsync<Competition>("competitions")).Select(competition => competition.Id),
            .. (await LoadCollectionAsync<Store>("stores")).Select(store => store.Id),
        ];

        ids.ShouldNotBeEmpty();
        ids.ShouldAllBe(id => id.StartsWith(AcceptanceIdPrefix, StringComparison.Ordinal));
        ids.Distinct(StringComparer.Ordinal).Count().ShouldBe(ids.Count, "fixture ids must be unique across the dataset");
    }

    [Fact]
    public async Task EventFixtures_ResolveDatesConsistentWithSeedTime()
    {
        DateTime loadTime = DateTime.UtcNow;
        List<BjjEvent> events = await LoadCollectionAsync<BjjEvent>("bjj-events");

        BjjEvent finished = events.Where(e => e.Name == FinishedEventName).ShouldHaveSingleItem();
        finished.Schedule.EndDate.ShouldNotBeNull().ShouldBeLessThan(loadTime, "the finished event fixture must already be over at seed time");

        foreach (BjjEvent upcoming in events.Where(e => e.Name != FinishedEventName))
        {
            upcoming.Schedule.StartDate.ShouldNotBeNull().ShouldBeGreaterThan(loadTime, $"'{upcoming.Name}' must be upcoming at seed time");
            upcoming.Schedule.EndDate.ShouldNotBeNull().ShouldBeGreaterThan(loadTime + MinListingLifetime, $"'{upcoming.Name}' must stay listed for at least {MinListingLifetime.TotalDays:0} day(s) after seeding");
        }
    }

    [Fact]
    public async Task CompetitionFixtures_ResolveDatesConsistentWithSeedTime()
    {
        DateTime loadTime = DateTime.UtcNow;
        List<Competition> competitions = await LoadCollectionAsync<Competition>("competitions");

        Competition finished = competitions.Where(c => c.Slug == FinishedCompetitionSlug).ShouldHaveSingleItem();
        finished.EndDate.ShouldNotBeNull().ShouldBeLessThan(loadTime, "the finished competition fixture must already be over at seed time");

        List<Competition> published = [.. competitions.Where(c => c.Slug != FinishedCompetitionSlug).OrderBy(c => c.StartDate)];
        published.Select(c => c.Slug).ShouldBe(
            [
                "athlone-grappling-invitational",
                "wicklow-no-gi-open",
                "shannonside-bjj-championship",
                "donegal-winter-gi-classic",
            ],
            "the acceptance suite asserts this start-date ordering");

        foreach (Competition competition in published)
        {
            competition.EndDate.ShouldNotBeNull().ShouldBeGreaterThan(loadTime + MinListingLifetime, $"'{competition.Slug}' must stay listed for at least {MinListingLifetime.TotalDays:0} day(s) after seeding");
        }
    }

    [Fact]
    public async Task PastFixtures_StayFarInsideTheTtlHorizon()
    {
        DateTime loadTime = DateTime.UtcNow;

        BjjEvent finishedEvent = (await LoadCollectionAsync<BjjEvent>("bjj-events"))
            .Where(e => e.Name == FinishedEventName).ShouldHaveSingleItem();
        finishedEvent.ComputeExpiresAt().ShouldNotBeNull().ShouldBeGreaterThan(loadTime + MinTtlHeadroom, "the finished event fixture would be TTL-purged instead of filtered");

        Competition finishedCompetition = (await LoadCollectionAsync<Competition>("competitions"))
            .Where(c => c.Slug == FinishedCompetitionSlug).ShouldHaveSingleItem();
        finishedCompetition.ComputeExpiresAt().ShouldNotBeNull().ShouldBeGreaterThan(loadTime + MinTtlHeadroom, "the finished competition fixture would be TTL-purged instead of filtered");
    }

    private static async Task<List<T>> LoadCollectionAsync<T>(string collection)
        where T : BaseEntity
    {
        string dir = Path.Combine(DataTestDir, collection);
        Directory.Exists(dir).ShouldBeTrue($"expected test dataset directory '{dir}'");

        List<T> entities = [];
        foreach (string file in Directory.EnumerateFiles(dir, "*.json")
                     .Where(f => !Path.GetFileName(f).StartsWith('_'))
                     .Order(StringComparer.OrdinalIgnoreCase))
        {
            (List<T>? loaded, string? error) = await EntityLoader.LoadAsync<T>(file, EntityLoader.TestOptions);
            error.ShouldBeNull($"failed to load '{file}': {error}");
            entities.AddRange(loaded.ShouldNotBeNull());
        }

        entities.ShouldNotBeEmpty($"no fixtures found in '{dir}'");
        return entities;
    }
}
