// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using DotNet.Testcontainers.Builders;

using Testcontainers.MongoDb;

namespace BjjEire.Core.Fixtures;

// Process-wide shared Mongo container. Multiple fixture instances (one per xUnit
// collection, plus per-test isolation/rate-limit fixtures) all point at the same
// Mongo; isolation between callers is provided by per-WebApplicationFactory
// database names. The container is started once on first use and disposed at
// process exit; Ryuk is the safety net if the process is killed abruptly.
public class MongoDbTestContainerFixture : DatabaseBaseFixture<MongoDbContainer>
{
    private static readonly Lazy<MongoDbContainer> SharedContainer = new(CreateContainer);
    private static readonly SemaphoreSlim StartLock = new(1, 1);
    private static volatile bool _started;

    static MongoDbTestContainerFixture()
    {
        AppDomain.CurrentDomain.ProcessExit += static (_, _) =>
        {
            if (!SharedContainer.IsValueCreated)
            {
                return;
            }

            try
            {
                // ProcessExit runs synchronously — the runtime tears the process down
                // when the handler returns, so we must block here. Ryuk reaps on timeout.
#pragma warning disable VSTHRD002
                _ = SharedContainer.Value.DisposeAsync().AsTask().Wait(TimeSpan.FromSeconds(5));
#pragma warning restore VSTHRD002
            }
            catch
            {
                // Ryuk will reap on a clean Docker host; nothing actionable here.
            }
        };
    }

    public MongoDbTestContainerFixture() => Container = SharedContainer.Value;

    public string ConnectionString => Container.GetConnectionString();

    public override async Task StartContainerAsync()
    {
        if (_started)
        {
            return;
        }

        await StartLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_started)
            {
                return;
            }

            await Container.StartAsync().ConfigureAwait(false);
            _started = true;
        }
        finally
        {
            _ = StartLock.Release();
        }
    }

    // No-ops: the shared container's lifetime is bound to the test process,
    // not to any single fixture instance. Cleanup runs from ProcessExit.
    public override Task StopContainerAsync() => Task.CompletedTask;

    public override Task DisposeAsync() => Task.CompletedTask;

    private static MongoDbContainer CreateContainer() =>
        new MongoDbBuilder("mongo:7.0")
            .WithUsername("testUserMongo")
            .WithPassword("testPassMongo")
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilCommandIsCompleted("mongosh", "--eval", "db.adminCommand('ping')"))
            .Build();
}
