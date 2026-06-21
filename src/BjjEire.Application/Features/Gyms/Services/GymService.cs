// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Interfaces;
using BjjEire.Application.Features.Gyms.Caching;
using BjjEire.Domain.Entities.Gyms;

using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace BjjEire.Application.Features.Gyms.Services;

public class GymService(
    IRepository<Gym> gymRepository,
    HybridCache hybridCache,
    ILogger<GymService> logger) : IGymService
{
    public virtual async Task<Gym> GetByIdAsync(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        GymLog.GettingById(logger, id);
        return await hybridCache.GetOrCreateAsync(
            GymCacheKeys.ById(id),
            async ct => await gymRepository.GetByIdAsync(id, ct),
            tags: [GymCacheKeys.Tag]);
    }

    public virtual async Task InsertAsync(Gym gym)
    {
        ArgumentNullException.ThrowIfNull(gym);
        Gym inserted = await gymRepository.InsertAsync(gym);
        GymLog.Inserted(logger, inserted.Id);
        await InvalidateAndPrimeAsync(inserted);
    }

    public virtual async Task UpdateAsync(Gym gym)
    {
        ArgumentNullException.ThrowIfNull(gym);
        Gym updated = await gymRepository.UpdateAsync(gym);
        GymLog.Updated(logger, updated.Id);
        await InvalidateAndPrimeAsync(updated);
    }

    public virtual async Task DeleteAsync(Gym gym)
    {
        ArgumentNullException.ThrowIfNull(gym);
        _ = await gymRepository.DeleteAsync(gym);
        GymLog.Deleted(logger, gym.Id);
        // Hard invalidate only — no write-through after delete.
        await hybridCache.RemoveAsync(GymCacheKeys.ById(gym.Id));
        await hybridCache.RemoveByTagAsync(GymCacheKeys.Tag);
    }

    // Write-through: evict tag-scoped entries (list pages + by-id) so any stale
    // value is gone, then immediately prime the by-id key with the fresh entity.
    // Order matters — Set must come after RemoveByTag, otherwise the tag-remove
    // would clobber the freshly-set value.
    private async Task InvalidateAndPrimeAsync(Gym fresh)
    {
        await hybridCache.RemoveByTagAsync(GymCacheKeys.Tag);
        await hybridCache.SetAsync(
            GymCacheKeys.ById(fresh.Id),
            fresh,
            tags: [GymCacheKeys.Tag]);
    }
}
