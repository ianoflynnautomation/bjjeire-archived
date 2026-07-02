// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

namespace BjjEire.Seeder;

internal static class EnvironmentGuard
{
    internal static bool IsAllowed(bool isForce) => IsAllowed(ResolveEnvironment(), isForce);

    internal static bool IsAllowed(string environment, bool isForce)
    {
        ArgumentNullException.ThrowIfNull(environment);

        if (environment.Equals("Development", StringComparison.OrdinalIgnoreCase) || isForce)
            return true;

        Console.Error.WriteLine($"ERROR: Seeder refused — environment is '{environment}'.");
        Console.Error.WriteLine("Set ASPNETCORE_ENVIRONMENT=Development or pass --force to override.");
        return false;
    }

    private static string ResolveEnvironment() =>
        Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
        ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
        ?? "Development";
}
