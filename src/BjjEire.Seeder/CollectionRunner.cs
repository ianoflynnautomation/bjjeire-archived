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
        Func<SeederService, string, CancellationToken, Task<SeedResult>> Seed,
        Func<SeederService, IReadOnlyCollection<string>, CancellationToken, Task<int>> Prune);

    internal static readonly Collection[] All =
    [
        new("Gym",         "gyms",         typeof(Gym),         (s, f, ct) => s.SeedAsync<Gym>(f, ct),         (s, ids, ct) => s.PruneAsync<Gym>(ids, ct)),
        new("BjjEvent",    "bjj-events",   typeof(BjjEvent),    (s, f, ct) => s.SeedAsync<BjjEvent>(f, ct),    (s, ids, ct) => s.PruneAsync<BjjEvent>(ids, ct)),
        new("Competition", "competitions", typeof(Competition), (s, f, ct) => s.SeedAsync<Competition>(f, ct), (s, ids, ct) => s.PruneAsync<Competition>(ids, ct)),
        new("Store",       "stores",       typeof(Store),       (s, f, ct) => s.SeedAsync<Store>(f, ct),       (s, ids, ct) => s.PruneAsync<Store>(ids, ct)),
    ];

    private const string ProductionDataDir = "data";
    internal const string TestDataDir = "data-test";
    private const string DatasetEnvVar = "SEED_DATASET";
    private const string TestDataset = "test";

    internal static string[] ResolveDataSources(string slug, string? baseDirectory = null)
    {
        string root = baseDirectory ?? AppContext.BaseDirectory;

        return [.. DataRoots(root).SelectMany(dir => EnumerateSeedFiles(Path.Combine(dir, slug)))];
    }

    private static IEnumerable<string> DataRoots(string baseDirectory)
    {
        yield return Path.Combine(baseDirectory, ProductionDataDir);
        if (UseTestDataset())
            yield return Path.Combine(baseDirectory, TestDataDir);
    }

    private static IEnumerable<string> EnumerateSeedFiles(string dir)
    {
        if (!Directory.Exists(dir))
            return [];

        return Directory.EnumerateFiles(dir, "*.json", SearchOption.TopDirectoryOnly)
            .Where(f => !Path.GetFileName(f).StartsWith('_'))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase);
    }

    private static bool UseTestDataset()
        => string.Equals(
            Environment.GetEnvironmentVariable(DatasetEnvVar),
            TestDataset,
            StringComparison.OrdinalIgnoreCase);

    internal static async Task<int> RunAsync(SeederService seeder, string? filter, bool prune, CancellationToken cancellationToken)
    {
        Collection[] toRun = filter is null
            ? All
            : All.Where(c => c.Name == filter).ToArray();

        if (toRun.Length == 0)
        {
            await Console.Error.WriteLineAsync($"ERROR: Unknown collection '{filter}'. Valid values: {string.Join(", ", All.Select(c => c.Name))}");
            return ExitCodes.Failure;
        }

        int exitCode = ExitCodes.Success;
        foreach (Collection c in toRun)
        {
            List<string> seededIds = [];
            foreach (string file in ResolveDataSources(c.Slug))
            {
                SeedResult result = await c.Seed(seeder, file, cancellationToken);
                exitCode |= result.ExitCode;
                seededIds.AddRange(result.Ids);
            }

            if (prune)
                exitCode |= await c.Prune(seeder, seededIds, cancellationToken);
        }

        return exitCode;
    }
}
