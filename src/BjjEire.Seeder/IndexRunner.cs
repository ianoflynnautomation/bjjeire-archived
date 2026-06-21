// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Domain.Entities.BjjEvents;
using BjjEire.Domain.Entities.Competitions;
using BjjEire.Domain.Entities.Gyms;
using BjjEire.Domain.Entities.Stores;

namespace BjjEire.Seeder;

internal static class IndexRunner
{
    internal static async Task<int> RunAsync(IMongoDatabase db, bool dryRun)
    {
        await Console.Out.WriteLineAsync("\n── Indexes ──");

        if (dryRun)
        {
            await Console.Out.WriteLineAsync("  [DRY RUN] Skipping index creation.");
            return 0;
        }

        try
        {
            await EnsureAsync(db.GetCollection<Gym>("Gym"), "ix_gym_status_county_name",
                Builders<Gym>.IndexKeys.Ascending(g => g.Status).Ascending(g => g.County).Ascending(g => g.Name));

            await EnsureAsync(db.GetCollection<BjjEvent>("BjjEvent"), "ix_event_county_status_endDate",
                Builders<BjjEvent>.IndexKeys.Ascending(e => e.County).Ascending(e => e.Status).Ascending(e => e.Schedule.EndDate));

            // TTL: hard-delete past events after their grace window. TTL indexes must
            // be single-field; the field is BSON Date; expireAfter=0 means "expire at
            // the date stored in the field." See BjjEvent.ExpiresAt for grace policy.
            await EnsureAsync(db.GetCollection<BjjEvent>("BjjEvent"), "ttl_event_expiresAt",
                Builders<BjjEvent>.IndexKeys.Ascending(e => e.ExpiresAt),
                expireAfter: TimeSpan.Zero);

            await EnsureAsync(db.GetCollection<Competition>("Competition"), "ix_competition_isActive_endDate",
                Builders<Competition>.IndexKeys.Ascending(c => c.IsActive).Ascending(c => c.EndDate));

            await EnsureAsync(db.GetCollection<Competition>("Competition"), "ix_competition_slug_unique",
                Builders<Competition>.IndexKeys.Ascending(c => c.Slug), unique: true);

            await EnsureAsync(db.GetCollection<Competition>("Competition"), "ttl_competition_expiresAt",
                Builders<Competition>.IndexKeys.Ascending(c => c.ExpiresAt),
                expireAfter: TimeSpan.Zero);

            await EnsureAsync(db.GetCollection<Store>("Store"), "ix_store_isActive_name",
                Builders<Store>.IndexKeys.Ascending(s => s.IsActive).Ascending(s => s.Name));

            return 0;
        }
        catch (MongoException ex)
        {
            await Console.Error.WriteLineAsync($"  ERROR: {ex.Message}");
            return 1;
        }
    }

    private static async Task EnsureAsync<T>(IMongoCollection<T> collection, string name, IndexKeysDefinition<T> keys, bool unique = false, TimeSpan? expireAfter = null)
    {
        CreateIndexOptions options = new() { Name = name, Unique = unique };
        if (expireAfter is { } ttl)
            options.ExpireAfter = ttl;
        CreateIndexModel<T> model = new(keys, options);
        string created = await collection.Indexes.CreateOneAsync(model);
        await Console.Out.WriteLineAsync($"  {collection.CollectionNamespace.CollectionName}: {created}");
    }
}
