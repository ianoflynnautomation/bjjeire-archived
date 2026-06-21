// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Seeder;

string? collectionFilter = args.SkipWhile(a => a != "--collection").Skip(1).FirstOrDefault();

if (args.Contains("--validate"))
{
    Console.WriteLine("Validating data files against Domain entities (strict)...");
    return await ValidationRunner.RunAsync(collectionFilter);
}

bool isDryRun = args.Contains("--dry-run");
bool isForce = args.Contains("--force");
bool isPrune = args.Contains("--prune");

if (!EnvironmentGuard.IsAllowed(isForce)) return 1;
if (isDryRun) Console.WriteLine("[DRY RUN] No changes will be written to the database.");
if (isPrune) Console.WriteLine("[PRUNE] Documents not present in JSON sources will be deleted.");

IMongoDatabase db = DatabaseFactory.Build();
SeederService seeder = new(db, isDryRun);

int exitCode = await IndexRunner.RunAsync(db, isDryRun);
exitCode |= await CollectionRunner.RunAsync(seeder, collectionFilter, isPrune);

Console.WriteLine(exitCode == 0 ? "\nSeeding completed successfully." : "\nSeeding completed with errors.");
return exitCode;
