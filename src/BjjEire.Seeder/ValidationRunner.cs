// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

namespace BjjEire.Seeder;

internal static class ValidationRunner
{
    internal static async Task<int> RunAsync(string? filter, CancellationToken cancellationToken = default)
    {
        CollectionRunner.Collection[] toRun = filter is null
            ? CollectionRunner.All
            : CollectionRunner.All.Where(c => c.Name == filter).ToArray();

        if (toRun.Length == 0)
        {
            await Console.Error.WriteLineAsync($"ERROR: Unknown collection '{filter}'. Valid values: {string.Join(", ", CollectionRunner.All.Select(c => c.Name))}");
            return ExitCodes.Failure;
        }

        int failed = 0;
        int total = 0;

        foreach (CollectionRunner.Collection? c in toRun)
        {
            string[] files = CollectionRunner.ResolveDataSources(c.Slug);
            await Console.Out.WriteLineAsync($"\n── {c.Name} ({files.Length} file{(files.Length == 1 ? "" : "s")}) ──");

            foreach (string file in files)
            {
                total++;
                string? error = await EntityLoader.ValidateAsync(c.EntityType, file, EntityLoader.ResolveOptions(file, strict: true), cancellationToken);
                if (error is null)
                {
                    await Console.Out.WriteLineAsync($"  OK    {file}");
                }
                else
                {
                    failed++;
                    await Console.Error.WriteLineAsync($"  FAIL  {file}\n        {error}");
                }
            }
        }

        await Console.Out.WriteLineAsync($"\n{total - failed}/{total} files valid.");
        return failed > 0 ? ExitCodes.Failure : ExitCodes.Success;
    }
}
