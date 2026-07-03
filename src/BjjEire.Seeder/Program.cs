// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Seeder;

(SeederArgs? parsed, string? parseError) = SeederArgsParser.Parse(args);
if (parseError is not null)
{
    await Console.Error.WriteLineAsync($"ERROR: {parseError}");
    Console.WriteLine();
    Console.WriteLine(SeederArgsParser.Usage);
    return ExitCodes.Failure;
}

SeederArgs options = parsed!;
if (options.Help)
{
    Console.WriteLine(SeederArgsParser.Usage);
    return ExitCodes.Success;
}

using CancellationTokenSource cts = new();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    Console.WriteLine("\nCancellation requested — finishing current operation...");
    cts.Cancel();
};

try
{
    if (options.Validate)
    {
        Console.WriteLine("Validating data files against Domain entities (strict)...");
        return await ValidationRunner.RunAsync(options.Collection, cts.Token);
    }

    if (!EnvironmentGuard.IsAllowed(options.Force))
        return ExitCodes.Failure;
    if (options.DryRun)
        Console.WriteLine("[DRY RUN] No changes will be written to the database.");
    if (options.Prune)
        Console.WriteLine("[PRUNE] Documents not present in JSON sources will be deleted.");

    IMongoDatabase db = DatabaseFactory.Build();
    SeederService seeder = new(db, options.DryRun, new SystemSeederConsole());

    int exitCode = await IndexRunner.RunAsync(db, options.DryRun, cts.Token);
    exitCode |= await CollectionRunner.RunAsync(seeder, options.Collection, options.Prune, cts.Token);

    Console.WriteLine(exitCode == 0 ? "\nSeeding completed successfully." : "\nSeeding completed with errors.");
    return exitCode;
}
catch (OperationCanceledException)
{
    await Console.Error.WriteLineAsync("\nSeeding cancelled.");
    return ExitCodes.Cancelled;
}
catch (Exception ex)
{
    await Console.Error.WriteLineAsync($"\nSeeding failed: {ex.GetType().Name}: {ex.Message}");
    return ExitCodes.Failure;
}
