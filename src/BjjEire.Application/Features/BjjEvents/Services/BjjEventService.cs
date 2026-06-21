// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Interfaces;
using BjjEire.Application.Features.BjjEvents.Caching;
using BjjEire.Domain.Entities.BjjEvents;

using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace BjjEire.Application.Features.BjjEvents.Services;

public sealed class BjjEventService(
    IRepository<BjjEvent> bjjEventRepository,
    HybridCache hybridCache,
    ILogger<BjjEventService> logger) : IBjjEventService
{
    public async Task<BjjEvent> GetByIdAsync(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        BjjEventLog.GettingById(logger, id);
        return await hybridCache.GetOrCreateAsync(
            BjjEventCacheKeys.ById(id),
            async ct => await bjjEventRepository.GetByIdAsync(id, ct),
            tags: [BjjEventCacheKeys.Tag]);
    }

    public async Task InsertAsync(BjjEvent bjjEvent)
    {
        ArgumentNullException.ThrowIfNull(bjjEvent);
        BjjEvent inserted = await bjjEventRepository.InsertAsync(bjjEvent);
        BjjEventLog.Inserted(logger, inserted.Id);
        await InvalidateAndPrimeAsync(inserted);
    }

    public async Task UpdateAsync(BjjEvent bjjEvent)
    {
        ArgumentNullException.ThrowIfNull(bjjEvent);
        BjjEvent updated = await bjjEventRepository.UpdateAsync(bjjEvent);
        BjjEventLog.Updated(logger, updated.Id);
        await InvalidateAndPrimeAsync(updated);
    }

    public async Task DeleteAsync(BjjEvent bjjEvent)
    {
        ArgumentNullException.ThrowIfNull(bjjEvent);
        _ = await bjjEventRepository.DeleteAsync(bjjEvent);
        BjjEventLog.Deleted(logger, bjjEvent.Id);
        // Hard invalidate only — no write-through after delete.
        await hybridCache.RemoveAsync(BjjEventCacheKeys.ById(bjjEvent.Id));
        await hybridCache.RemoveByTagAsync(BjjEventCacheKeys.Tag);
    }

    // Write-through: evict tag-scoped entries (list pages + by-id) so any stale
    // value is gone, then immediately prime the by-id key with the fresh entity.
    // Order matters — Set must come after RemoveByTag, otherwise the tag-remove
    // would clobber the freshly-set value.
    private async Task InvalidateAndPrimeAsync(BjjEvent fresh)
    {
        await hybridCache.RemoveByTagAsync(BjjEventCacheKeys.Tag);
        await hybridCache.SetAsync(
            BjjEventCacheKeys.ById(fresh.Id),
            fresh,
            tags: [BjjEventCacheKeys.Tag]);
    }
}
