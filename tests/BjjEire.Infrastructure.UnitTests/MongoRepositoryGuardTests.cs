// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

namespace BjjEire.Infrastructure.UnitTests;

// Verifies that per-document repository methods reject empty/whitespace ids
// rather than silently degrading to UpdateMany — the bug class that motivated
// the guard. See feedback_keep_api_surface for the "harden, don't delete" rule.
[Trait("Category", "Infrastructure")]
[Trait("Category", "Unit")]
public sealed class MongoRepositoryGuardTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task UpdateFieldAsync_BlankId_ThrowsArgumentException(string? id)
    {
        MongoRepository<TestEntity> repo = BuildRepository();

        ArgumentException ex = await Should.ThrowAsync<ArgumentException>(() =>
            repo.UpdateFieldAsync(id!, e => e.Id, "value"));

        ex.ParamName.ShouldBe("id");
        ex.Message.ShouldContain("UpdateManyAsync");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task IncFieldAsync_BlankId_ThrowsArgumentException(string? id)
    {
        MongoRepository<TestEntity> repo = BuildRepository();

        await Should.ThrowAsync<ArgumentException>(() =>
            repo.IncFieldAsync<int>(id!, e => 1, 1));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AddToSetAsync_BlankId_ThrowsArgumentException(string? id)
    {
        MongoRepository<TestEntity> repo = BuildRepository();

        await Should.ThrowAsync<ArgumentException>(() =>
            repo.AddToSetAsync<string>(id!, _ => new List<string>(), "value"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task UpdateToSetAsync_TyTzOverload_BlankId_ThrowsArgumentException(string? id)
    {
        MongoRepository<TestEntity> repo = BuildRepository();

        await Should.ThrowAsync<ArgumentException>(() =>
            repo.UpdateToSetAsync<string, string>(
                id!,
                _ => new List<string>(),
                s => s,
                "match",
                "value"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task UpdateToSetAsync_PredicateOverload_BlankId_ThrowsArgumentException(string? id)
    {
        MongoRepository<TestEntity> repo = BuildRepository();

        await Should.ThrowAsync<ArgumentException>(() =>
            repo.UpdateToSetAsync<string>(
                id!,
                _ => new List<string>(),
                s => s == "x",
                "value"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task PullFilterAsync_TyTzOverload_BlankId_ThrowsArgumentException(string? id)
    {
        MongoRepository<TestEntity> repo = BuildRepository();

        await Should.ThrowAsync<ArgumentException>(() =>
            repo.PullFilterAsync<string, string>(
                id!,
                _ => new List<string>(),
                s => s,
                "match"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task PullFilterAsync_PredicateOverload_BlankId_ThrowsArgumentException(string? id)
    {
        MongoRepository<TestEntity> repo = BuildRepository();

        await Should.ThrowAsync<ArgumentException>(() =>
            repo.PullFilterAsync<string>(
                id!,
                _ => new List<string>(),
                s => s == "x"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task PullAsync_BlankId_ThrowsArgumentException(string? id)
    {
        MongoRepository<TestEntity> repo = BuildRepository();

        await Should.ThrowAsync<ArgumentException>(() =>
            repo.PullAsync(id!, _ => new List<string>(), "element"));
    }

    private static MongoRepository<TestEntity> BuildRepository()
    {
        Mock<IMongoCollection<TestEntity>> collectionMock = new();
        Mock<IMongoDatabase> dbMock = new();
        _ = dbMock
            .Setup(d => d.GetCollection<TestEntity>(It.IsAny<string>(), It.IsAny<MongoCollectionSettings>()))
            .Returns(collectionMock.Object);

        return new MongoRepository<TestEntity>(
            dbMock.Object,
            new Mock<IAuditInfoProvider>().Object,
            new Mock<ILogger<MongoRepository<TestEntity>>>().Object);
    }
}
