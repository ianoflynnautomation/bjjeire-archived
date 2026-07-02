// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

namespace BjjEire.Seeder;

internal sealed record SeederArgs(
    bool Validate,
    bool DryRun,
    bool Force,
    bool Prune,
    string? Collection,
    bool Help);

internal static class SeederArgsParser
{
    public const string Usage = """
        BjjEire seeder — loads data/*.json into MongoDB.

        Usage: dotnet run --project src/BjjEire.Seeder -- [options]

        Options:
          --validate              Validate data files against Domain entities (strict); no DB writes.
          --dry-run               Report what would change without writing to the database.
          --prune                 Delete documents not present in the JSON sources.
          --force                 Allow running outside the Development environment.
          --collection <Name>     Restrict to one collection: Gym | BjjEvent | Competition | Store.
          --help, -h              Show this help.
        """;

    public static (SeederArgs? Args, string? Error) Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        bool validate = false, dryRun = false, force = false, prune = false, help = false;
        string? collection = null;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--validate":
                    validate = true;
                    break;
                case "--dry-run":
                    dryRun = true;
                    break;
                case "--force":
                    force = true;
                    break;
                case "--prune":
                    prune = true;
                    break;
                case "--help" or "-h":
                    help = true;
                    break;
                case "--collection":
                    if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                        return (null, "Option '--collection' requires a value (e.g. --collection Gym).");
                    collection = args[++i];
                    break;
                default:
                    return (null, $"Unknown argument '{args[i]}'. Use --help to see valid options.");
            }
        }

        return (new SeederArgs(validate, dryRun, force, prune, collection, help), null);
    }
}
