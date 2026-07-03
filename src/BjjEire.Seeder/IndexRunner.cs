// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Infrastructure.Data.Mongo;

namespace BjjEire.Seeder;

internal static class IndexRunner
{
    internal static async Task<int> RunAsync(IMongoDatabase db, bool dryRun, CancellationToken cancellationToken = default)
    {
        await Console.Out.WriteLineAsync("\n── Indexes ──");

        if (dryRun)
        {
            await Console.Out.WriteLineAsync("  [DRY RUN] Skipping index creation.");
            return ExitCodes.Success;
        }

        try
        {
            await MongoIndexCatalog.EnsureAllAsync(
                db,
                onIndexEnsured: (collection, index) =>
                    Console.Out.WriteLine($"  {collection}: {index}"),
                cancellationToken: cancellationToken);
            return ExitCodes.Success;
        }
        catch (MongoException ex)
        {
            await Console.Error.WriteLineAsync($"  ERROR: {ex.Message}");
            return ExitCodes.Failure;
        }
    }
}
