// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Entities;
using BjjEire.Infrastructure.Data.Mongo;

namespace BjjEire.Seeder;

public sealed record SeedResult(int ExitCode, IReadOnlyList<string> Ids);

public class SeederService(IMongoDatabase db, bool dryRun)
{
    public async Task<SeedResult> SeedAsync<T>(string jsonPath, CancellationToken cancellationToken = default) where T : BaseEntity
    {
        string collectionName = MongoCollectionNaming.For<T>();
        await Console.Out.WriteLineAsync($"\n── {collectionName} ({jsonPath}) ──");

        List<T>? entities = await LoadEntitiesAsync<T>(jsonPath, cancellationToken);
        if (entities is null)
            return new SeedResult(1, []);
        if (entities.Count == 0)
        {
            await Console.Out.WriteLineAsync("  No documents found — skipping.");
            return new SeedResult(0, []);
        }

        IMongoCollection<T> collection = db.GetCollection<T>(collectionName);
        IReadOnlyList<string> ids = entities.Select(e => e.Id).ToList();

        if (dryRun)
            return await DryRunAsync(collection, entities, ids, cancellationToken);

        return await BulkUpsertAsync(collection, entities, ids, cancellationToken);
    }

    public async Task<int> PruneAsync<T>(IReadOnlyCollection<string> keepIds, CancellationToken cancellationToken = default) where T : BaseEntity
    {
        string collectionName = MongoCollectionNaming.For<T>();
        if (keepIds.Count == 0)
        {
            await Console.Out.WriteLineAsync($"  Skipping prune for {collectionName}: no seeded ids (empty source).");
            return 0;
        }

        IMongoCollection<T> collection = db.GetCollection<T>(collectionName);
        FilterDefinition<T> filter = Builders<T>.Filter.Nin(e => e.Id, keepIds);

        if (dryRun)
        {
            long stale = await collection.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
            await Console.Out.WriteLineAsync($"  [DRY RUN] Would prune {stale} stale document(s) from {collectionName}.");
            return 0;
        }

        DeleteResult result = await collection.DeleteManyAsync(filter, cancellationToken);
        await Console.Out.WriteLineAsync($"  Pruned {result.DeletedCount} stale document(s) from {collectionName}.");
        return 0;
    }

    private static async Task<List<T>?> LoadEntitiesAsync<T>(string jsonPath, CancellationToken cancellationToken) where T : BaseEntity
    {
        (List<T>? entities, string? error) = await EntityLoader.LoadAsync<T>(jsonPath, EntityLoader.PermissiveOptions, cancellationToken);
        if (error is not null)
            await Console.Error.WriteLineAsync($"  ERROR: {error}");
        return entities;
    }

    private static async Task<SeedResult> DryRunAsync<T>(IMongoCollection<T> collection, List<T> entities, IReadOnlyList<string> ids, CancellationToken cancellationToken) where T : BaseEntity
    {
        FilterDefinition<T> existsFilter = Builders<T>.Filter.In(e => e.Id, ids);
        List<string> existing = await collection.Find(existsFilter).Project(e => e.Id).ToListAsync(cancellationToken);
        HashSet<string> existingSet = [.. existing];
        int replace = entities.Count(e => existingSet.Contains(e.Id));
        int insert = entities.Count - replace;
        await Console.Out.WriteLineAsync($"  [DRY RUN] Would insert {insert}, replace {replace}.");
        return new SeedResult(0, ids);
    }

    private static async Task<SeedResult> BulkUpsertAsync<T>(IMongoCollection<T> collection, List<T> entities, IReadOnlyList<string> ids, CancellationToken cancellationToken) where T : BaseEntity
    {
        // Seeder writes go through BulkWrite directly, not MongoRepository, so the
        // TTL stamping is applied here via the same shared helper the repository uses.
        foreach (T entity in entities)
        {
            entity.StampExpiry();
            if (entity is IExpiringEntity expiring)
                await Console.Out.WriteLineAsync($"  [STAMP] entity={typeof(T).Name} id={entity.Id} expiresAt={(expiring.ExpiresAt?.ToString("o") ?? "null")}");
        }

        List<WriteModel<T>> models = entities
            .Select(e => (WriteModel<T>)new ReplaceOneModel<T>(Builders<T>.Filter.Eq(x => x.Id, e.Id), e) { IsUpsert = true })
            .ToList();

        try
        {
            BulkWriteResult<T> result = await collection.BulkWriteAsync(models, new BulkWriteOptions { IsOrdered = false }, cancellationToken);
            int inserted = result.Upserts.Count;
            int replaced = (int)result.ModifiedCount;
            await Console.Out.WriteLineAsync($"  Result: {inserted} inserted, {replaced} replaced.");
            return new SeedResult(0, ids);
        }
        catch (MongoBulkWriteException<T> ex)
        {
            int inserted = ex.Result.Upserts.Count;
            int replaced = (int)ex.Result.ModifiedCount;
            int failed = ex.WriteErrors.Count;
            foreach (BulkWriteError err in ex.WriteErrors)
                await Console.Error.WriteLineAsync($"  FAILED idx {err.Index}: {err.Message}");
            await Console.Out.WriteLineAsync($"  Result: {inserted} inserted, {replaced} replaced, {failed} failed.");
            return new SeedResult(1, ids);
        }
    }
}
