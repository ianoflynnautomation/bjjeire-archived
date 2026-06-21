// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Entities.BjjEvents;
using BjjEire.Domain.Entities.Competitions;
using BjjEire.Domain.Entities.Gyms;
using BjjEire.Domain.Entities.Stores;

namespace BjjEire.Seeder;

internal static class CollectionRunner
{
    internal sealed record Collection(
        string Name,
        string Slug,
        Type EntityType,
        Func<SeederService, string, Task<SeedResult>> Seed,
        Func<SeederService, IReadOnlyCollection<string>, Task<int>> Prune);

    internal static readonly Collection[] All =
    [
        new("Gym",         "gyms",         typeof(Gym),         (s, f) => s.SeedAsync<Gym>("Gym", f),                 (s, ids) => s.PruneAsync<Gym>("Gym", ids)),
        new("BjjEvent",    "bjj-events",   typeof(BjjEvent),    (s, f) => s.SeedAsync<BjjEvent>("BjjEvent", f),       (s, ids) => s.PruneAsync<BjjEvent>("BjjEvent", ids)),
        new("Competition", "competitions", typeof(Competition), (s, f) => s.SeedAsync<Competition>("Competition", f), (s, ids) => s.PruneAsync<Competition>("Competition", ids)),
        new("Store",       "stores",       typeof(Store),       (s, f) => s.SeedAsync<Store>("Store", f),             (s, ids) => s.PruneAsync<Store>("Store", ids)),
    ];

    internal static string[] ResolveDataSources(string slug)
    {
        string dir = Path.Combine("data", slug);
        if (!Directory.Exists(dir))
            return [];

        return Directory.EnumerateFiles(dir, "*.json", SearchOption.TopDirectoryOnly)
            .Where(f => !Path.GetFileName(f).StartsWith('_'))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    internal static async Task<int> RunAsync(SeederService seeder, string? filter, bool prune)
    {
        Collection[] toRun = filter is null
            ? All
            : All.Where(c => c.Name == filter).ToArray();

        if (toRun.Length == 0)
        {
            await Console.Error.WriteLineAsync($"ERROR: Unknown collection '{filter}'. Valid values: {string.Join(", ", All.Select(c => c.Name))}");
            return 1;
        }

        int exitCode = 0;
        foreach (Collection c in toRun)
        {
            List<string> seededIds = [];
            foreach (string file in ResolveDataSources(c.Slug))
            {
                SeedResult result = await c.Seed(seeder, file);
                exitCode |= result.ExitCode;
                seededIds.AddRange(result.Ids);
            }

            if (prune)
                exitCode |= await c.Prune(seeder, seededIds);
        }

        return exitCode;
    }
}
