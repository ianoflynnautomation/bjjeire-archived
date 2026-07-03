// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using System.Text.Json;
using System.Text.Json.Serialization;

using BjjEire.Domain.Entities;

namespace BjjEire.Seeder;

internal static class EntityLoader
{
    public static readonly JsonSerializerOptions ProductionOptions = BuildOptions(strict: false, relativeDates: false);
    public static readonly JsonSerializerOptions StrictProductionOptions = BuildOptions(strict: true, relativeDates: false);

    public static readonly JsonSerializerOptions TestOptions = BuildOptions(strict: false, relativeDates: true);
    public static readonly JsonSerializerOptions StrictTestOptions = BuildOptions(strict: true, relativeDates: true);

    public static JsonSerializerOptions ResolveOptions(string jsonPath, bool strict)
        => IsTestDataFile(jsonPath)
            ? (strict ? StrictTestOptions : TestOptions)
            : (strict ? StrictProductionOptions : ProductionOptions);

    internal static bool IsTestDataFile(string jsonPath)
        => jsonPath.Replace('\\', '/')
            .Contains($"/{CollectionRunner.TestDataDir}/", StringComparison.OrdinalIgnoreCase);

    private static JsonSerializerOptions BuildOptions(bool strict, bool relativeDates)
    {
        JsonSerializerOptions options = new()
        {
            PropertyNameCaseInsensitive = !strict,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters =
            {
                new JsonStringEnumConverter(),
                new TimeSpanJsonConverter(),
            },
        };

        if (strict)
            options.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;

        if (relativeDates)
            options.Converters.Add(new RelativeDateTimeConverter());

        return options;
    }

    public static async Task<(List<T>? entities, string? error)> LoadAsync<T>(string jsonPath, JsonSerializerOptions options, CancellationToken cancellationToken = default)
        where T : BaseEntity
    {
        if (!File.Exists(jsonPath))
            return (null, $"File not found: {jsonPath}");

        try
        {
            string json = await File.ReadAllTextAsync(jsonPath, cancellationToken);
            List<T>? entities = JsonSerializer.Deserialize<List<T>>(json, options);
            return (entities, null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (null, ex.Message);
        }
    }

    public static async Task<string?> ValidateAsync(Type entityType, string jsonPath, JsonSerializerOptions options, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(jsonPath))
            return $"File not found: {jsonPath}";

        try
        {
            string json = await File.ReadAllTextAsync(jsonPath, cancellationToken);
            Type listType = typeof(List<>).MakeGenericType(entityType);
            _ = JsonSerializer.Deserialize(json, listType, options);
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return ex.Message;
        }
    }
}
