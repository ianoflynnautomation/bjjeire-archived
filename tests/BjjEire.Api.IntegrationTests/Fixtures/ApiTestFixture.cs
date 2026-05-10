// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using Xunit;

namespace BjjEire.Api.IntegrationTests.Fixtures;

public class ApiTestFixture : IAsyncLifetime
{
    private readonly MongoDbTestContainerFixture _dbContainerFixture = new();
    public CustomWebApplicationFactory Factory { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await _dbContainerFixture.StartContainerAsync().ConfigureAwait(false);
        Factory = new CustomWebApplicationFactory(_dbContainerFixture.ConnectionString);
    }

    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync().ConfigureAwait(false);
        // Mongo container is shared assembly-wide and disposed at process exit.
        await _dbContainerFixture.DisposeAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }
}
