// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

namespace BjjEire.Seeder.UnitTests;

public sealed class CollectionRunnerDataSourceTests : IDisposable
{
    private readonly string _baseDir;

    public CollectionRunnerDataSourceTests()
    {
        _baseDir = Path.Combine(Path.GetTempPath(), $"seeder-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_baseDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_baseDir))
            Directory.Delete(_baseDir, recursive: true);
    }

    [Fact]
    public void ResolveDataSources_MissingDirectory_ReturnsEmpty()
        => CollectionRunner.ResolveDataSources("gyms", _baseDir).ShouldBeEmpty();

    [Fact]
    public void ResolveDataSources_ExcludesUnderscorePrefixedFiles()
    {
        string dir = Path.Combine(_baseDir, "data", "gyms");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "_template.json"), "[]");
        File.WriteAllText(Path.Combine(dir, "dublin.json"), "[]");

        string[] result = CollectionRunner.ResolveDataSources("gyms", _baseDir);

        result.Length.ShouldBe(1);
        Path.GetFileName(result[0]).ShouldBe("dublin.json");
    }

    [Fact]
    public void ResolveDataSources_ReturnsFilesSortedCaseInsensitively()
    {
        string dir = Path.Combine(_baseDir, "data", "gyms");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "cork.json"), "[]");
        File.WriteAllText(Path.Combine(dir, "Athlone.json"), "[]");
        File.WriteAllText(Path.Combine(dir, "belfast.json"), "[]");

        string[] result = CollectionRunner.ResolveDataSources("gyms", _baseDir)
            .Select(Path.GetFileName)
            .ToArray()!;

        result.ShouldBe(["Athlone.json", "belfast.json", "cork.json"]);
    }
}
