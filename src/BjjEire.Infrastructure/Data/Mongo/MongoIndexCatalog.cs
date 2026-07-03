// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Entities.BjjEvents;
using BjjEire.Domain.Entities.Competitions;
using BjjEire.Domain.Entities.Gyms;
using BjjEire.Domain.Entities.Stores;

using Microsoft.Extensions.Logging;

namespace BjjEire.Infrastructure.Data.Mongo;

public static class MongoIndexCatalog
{
    private static readonly TimeSpan ExpireAtStoredDate = TimeSpan.Zero;

    private const int IndexNotFoundCode = 27;

    public static async Task EnsureAllAsync(
        IMongoDatabase database,
        Action<string, string>? onIndexEnsured = null,
        ILogger? logger = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);

        await DropObsoleteAsync<BjjEvent>(database, "ix_event_county_status_endDate", logger, cancellationToken);

        await EnsureAsync(database, "ix_gym_status_county_name",
            Builders<Gym>.IndexKeys.Ascending(g => g.Status).Ascending(g => g.County).Ascending(g => g.Name),
            onIndexEnsured: onIndexEnsured, logger: logger, cancellationToken: cancellationToken);

        await EnsureAsync(database, "ix_event_isActive_endDate",
            Builders<BjjEvent>.IndexKeys.Ascending(e => e.IsActive).Ascending(e => e.Schedule.EndDate),
            onIndexEnsured: onIndexEnsured, logger: logger, cancellationToken: cancellationToken);

        await EnsureAsync(database, "ix_event_county_isActive",
            Builders<BjjEvent>.IndexKeys.Ascending(e => e.County).Ascending(e => e.IsActive),
            onIndexEnsured: onIndexEnsured, logger: logger, cancellationToken: cancellationToken);

        await EnsureAsync(database, "ttl_event_expiresAt",
            Builders<BjjEvent>.IndexKeys.Ascending(e => e.ExpiresAt),
            expireAfter: ExpireAtStoredDate, onIndexEnsured: onIndexEnsured, logger: logger, cancellationToken: cancellationToken);

        await EnsureAsync(database, "ix_competition_isActive_endDate",
            Builders<Competition>.IndexKeys.Ascending(c => c.IsActive).Ascending(c => c.EndDate),
            onIndexEnsured: onIndexEnsured, logger: logger, cancellationToken: cancellationToken);

        // Unique correctness constraint — critical: a failure to build this must fail fast.
        await EnsureAsync(database, "ix_competition_slug_unique",
            Builders<Competition>.IndexKeys.Ascending(c => c.Slug),
            unique: true, critical: true, onIndexEnsured: onIndexEnsured, logger: logger, cancellationToken: cancellationToken);

        await EnsureAsync(database, "ttl_competition_expiresAt",
            Builders<Competition>.IndexKeys.Ascending(c => c.ExpiresAt),
            expireAfter: ExpireAtStoredDate, onIndexEnsured: onIndexEnsured, logger: logger, cancellationToken: cancellationToken);

        await EnsureAsync(database, "ix_store_isActive_name",
            Builders<Store>.IndexKeys.Ascending(s => s.IsActive).Ascending(s => s.Name),
            onIndexEnsured: onIndexEnsured, logger: logger, cancellationToken: cancellationToken);
    }

    private static async Task EnsureAsync<T>(
        IMongoDatabase database,
        string name,
        IndexKeysDefinition<T> keys,
        bool unique = false,
        bool critical = false,
        TimeSpan? expireAfter = null,
        Action<string, string>? onIndexEnsured = null,
        ILogger? logger = null,
        CancellationToken cancellationToken = default)
    {
        string collectionName = MongoCollectionNaming.For<T>();
        IMongoCollection<T> collection = database.GetCollection<T>(collectionName);

        CreateIndexOptions options = new() { Name = name, Unique = unique };
        if (expireAfter is { } ttl)
            options.ExpireAfter = ttl;

        try
        {
            string created = await collection.Indexes.CreateOneAsync(
                new CreateIndexModel<T>(keys, options), cancellationToken: cancellationToken);

            onIndexEnsured?.Invoke(collectionName, created);
        }

        catch (MongoException ex) when (!critical)
        {
            if (logger is not null)
                MongoIndexCatalogLog.NonCriticalIndexFailed(logger, name, collectionName, ex);
        }
    }

    private static async Task DropObsoleteAsync<T>(
        IMongoDatabase database,
        string name,
        ILogger? logger,
        CancellationToken cancellationToken)
    {
        string collectionName = MongoCollectionNaming.For<T>();
        IMongoCollection<T> collection = database.GetCollection<T>(collectionName);
        try
        {
            await collection.Indexes.DropOneAsync(name, cancellationToken);
            if (logger is not null)
                MongoIndexCatalogLog.ObsoleteIndexRetired(logger, name, collectionName);
        }
        catch (MongoCommandException ex) when (ex.Code == IndexNotFoundCode)
        {
            if (logger is not null)
                MongoIndexCatalogLog.ObsoleteIndexAbsent(logger, name, collectionName);
        }
    }
}
