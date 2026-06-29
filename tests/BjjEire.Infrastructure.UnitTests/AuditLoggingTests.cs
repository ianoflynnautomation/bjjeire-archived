// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common;
using BjjEire.Domain.Entities.Auditing;
using BjjEire.Domain.Enums;

namespace BjjEire.Infrastructure.UnitTests;

[Trait("Category", "Infrastructure")]
[Trait("Category", "Unit")]
public sealed class AuditLoggingTests
{
    [Fact]
    public async Task DeleteManyAsync_RecordsAuditEntry()
    {
        Harness h = Harness.Create(deletedCount: 3);

        await h.Repo.DeleteManyAsync(_ => true);

        AuditLogEntry entry = h.SingleRecordedEntry();
        entry.Action.ShouldBe(AuditAction.DeleteMany);
        entry.EntityType.ShouldBe(nameof(TestEntity));
        entry.AffectedCount.ShouldBe(3);
        entry.Actor.ShouldBe("seeder");
        entry.CorrelationId.ShouldBe("corr-1");
    }

    [Fact]
    public async Task ClearAsync_RecordsAuditEntry()
    {
        Harness h = Harness.Create(deletedCount: 12);

        await h.Repo.ClearAsync();

        AuditLogEntry entry = h.SingleRecordedEntry();
        entry.Action.ShouldBe(AuditAction.Clear);
        entry.AffectedCount.ShouldBe(12);
    }

    [Fact]
    public async Task UpdateManyAsync_RecordsAuditEntry()
    {
        Harness h = Harness.Create(deletedCount: 5);

        _ = await h.Repo.UpdateManyAsync(_ => true, UpdateBuilder<TestEntity>.Create());

        AuditLogEntry entry = h.SingleRecordedEntry();
        entry.Action.ShouldBe(AuditAction.UpdateMany);
        entry.AffectedCount.ShouldBe(5);
    }

    [Fact]
    public async Task DeleteAsync_EntityCollection_RecordsAffectedIds()
    {
        Harness h = Harness.Create(deletedCount: 2);
        TestEntity a = new();
        TestEntity b = new();

        await h.Repo.DeleteAsync(new[] { a, b });

        AuditLogEntry entry = h.SingleRecordedEntry();
        entry.Action.ShouldBe(AuditAction.DeleteMany);
        entry.EntityIds.ShouldBe(new[] { a.Id, b.Id });
    }

    [Fact]
    public async Task DeleteAsync_SingleEntity_RecordsEntityId()
    {
        Harness h = Harness.Create(deletedCount: 1);
        TestEntity entity = new();

        await h.Repo.DeleteAsync(entity);

        AuditLogEntry entry = h.SingleRecordedEntry();
        entry.Action.ShouldBe(AuditAction.Delete);
        entry.EntityId.ShouldBe(entity.Id);
    }

    [Fact]
    public async Task DeleteManyAsync_WhenAuditFails_DoesNotThrow()
    {
        Harness h = Harness.Create(deletedCount: 1);
        h.Audit
            .Setup(a => a.RecordAsync(It.IsAny<AuditLogEntry>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit store down"));

        await Should.NotThrowAsync(() => h.Repo.DeleteManyAsync(_ => true));
    }

    [Fact]
    public async Task DeleteManyAsync_WithoutAuditRepository_DoesNotThrow()
    {
        Harness h = Harness.Create(deletedCount: 1, withAudit: false);

        await Should.NotThrowAsync(() => h.Repo.DeleteManyAsync(_ => true));
    }

    private sealed class Harness
    {
        public required MongoRepository<TestEntity> Repo { get; init; }
        public required Mock<IAuditLogRepository> Audit { get; init; }
        public required List<AuditLogEntry> Recorded { get; init; }

        public AuditLogEntry SingleRecordedEntry()
        {
            Recorded.Count.ShouldBe(1);
            return Recorded[0];
        }

        public static Harness Create(long deletedCount, bool withAudit = true)
        {
            Mock<IMongoCollection<TestEntity>> collection = new();
            DeleteResult result = new DeleteResult.Acknowledged(deletedCount);

            collection
                .Setup(c => c.DeleteManyAsync(It.IsAny<FilterDefinition<TestEntity>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(result);
            collection
                .Setup(c => c.DeleteOneAsync(It.IsAny<FilterDefinition<TestEntity>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(result);
            collection
                .Setup(c => c.UpdateManyAsync(
                    It.IsAny<FilterDefinition<TestEntity>>(),
                    It.IsAny<UpdateDefinition<TestEntity>>(),
                    It.IsAny<UpdateOptions>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UpdateResult.Acknowledged(deletedCount, deletedCount, null));

            Mock<IMongoDatabase> db = new();
            db.Setup(d => d.GetCollection<TestEntity>(It.IsAny<string>(), It.IsAny<MongoCollectionSettings>()))
              .Returns(collection.Object);

            Mock<IAuditInfoProvider> provider = new();
            provider.Setup(p => p.GetCurrentUser()).Returns("seeder");
            provider.Setup(p => p.GetCorrelationId()).Returns("corr-1");
            provider.Setup(p => p.GetCurrentDateTime()).Returns(DateTime.UtcNow);

            List<AuditLogEntry> recorded = [];
            Mock<IAuditLogRepository> audit = new();
            audit
                .Setup(a => a.RecordAsync(It.IsAny<AuditLogEntry>(), It.IsAny<CancellationToken>()))
                .Callback<AuditLogEntry, CancellationToken>((e, _) => recorded.Add(e))
                .Returns(Task.CompletedTask);

            MongoRepository<TestEntity> repo = new(
                db.Object,
                provider.Object,
                new Mock<ILogger<MongoRepository<TestEntity>>>().Object,
                withAudit ? audit.Object : null);

            return new Harness { Repo = repo, Audit = audit, Recorded = recorded };
        }
    }
}
