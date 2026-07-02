// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Exceptions;
using BjjEire.Application.Common.Interfaces;

using Microsoft.Extensions.DependencyInjection;

namespace BjjEire.Application.IntegrationTests.Infrastructure;

// Verifies MongoRepository.UpdateAsync enforces optimistic concurrency: the
// version bumps on each successful update, and an update built from a stale
// (already-superseded) copy is rejected. End-to-end against a real Mongo.
[Collection(BjjEventApplicationCollection.Name)]
[Trait("Feature", "OptimisticConcurrency")]
[Trait("Category", "Integration")]
public sealed class OptimisticConcurrencyIntegrationTests : ApplicationTestBase
{
    private readonly CustomApiFactory _apiFactory;

    public OptimisticConcurrencyIntegrationTests(CustomApiFactory apiFactory) : base(apiFactory)
    {
        _apiFactory = apiFactory;
    }

    [Fact]
    public async Task UpdateAsync_OnSuccess_IncrementsVersion()
    {
        CreateBjjEventResponse created = await SendAsync(BjjEventTestDataFactory.GetValidBjjEventCommand());
        string id = created.Data.Id!;

        BjjEvent loaded = (await LoadEntityAsync(id))!;
        loaded.Version.ShouldBe(0);

        await UpdateEntityAsync(loaded);

        BjjEvent reloaded = (await LoadEntityAsync(id))!;
        reloaded.Version.ShouldBe(1);
    }

    [Fact]
    public async Task UpdateAsync_WithStaleVersion_ThrowsConcurrencyException()
    {
        CreateBjjEventResponse created = await SendAsync(BjjEventTestDataFactory.GetValidBjjEventCommand());
        string id = created.Data.Id!;

        // Two independent copies loaded at the same (version 0) state.
        BjjEvent first = (await LoadEntityAsync(id))!;
        BjjEvent stale = (await LoadEntityAsync(id))!;

        // First writer wins — stored version advances to 1.
        await UpdateEntityAsync(first);

        // Second writer still holds version 0 → must be rejected.
        await Should.ThrowAsync<ConcurrencyException>(() => UpdateEntityAsync(stale));
    }

    private async Task<BjjEvent?> LoadEntityAsync(string id)
    {
        using IServiceScope scope = _apiFactory.Services.CreateScope();
        IRepository<BjjEvent> repo = scope.ServiceProvider.GetRequiredService<IRepository<BjjEvent>>();
        return await repo.GetByIdAsync(id);
    }

    private async Task UpdateEntityAsync(BjjEvent entity)
    {
        using IServiceScope scope = _apiFactory.Services.CreateScope();
        IRepository<BjjEvent> repo = scope.ServiceProvider.GetRequiredService<IRepository<BjjEvent>>();
        _ = await repo.UpdateAsync(entity);
    }
}
