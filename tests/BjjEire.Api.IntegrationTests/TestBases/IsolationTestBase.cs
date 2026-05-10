// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using System.Net.Http.Headers;

using BjjEire.Api.IntegrationTests.Fixtures;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Xunit;

namespace BjjEire.Api.IntegrationTests.TestBases;

/// <summary>
/// Sequential isolation base for tests that need a fresh in-process API host
/// (new <see cref="CustomWebApplicationFactory"/>, new DI container, new in-memory state)
/// per test method. Each test gets its own <see cref="ApiTestFixture"/>, which yields a
/// unique Mongo database name; the underlying Mongo container is shared assembly-wide
/// (see <see cref="MongoDbTestContainerFixture"/>) so per-test cost is a DB drop, not a
/// container restart. Tests in this collection run sequentially to avoid contention on
/// process-global state (rate-limit windows, etc.).
/// <para>
/// Use only for tests that need a fresh API process. Tests that touch Mongo
/// server-level state (cluster admin, replication, server-side JS) need a dedicated
/// container and should bypass this base.
/// </para>
/// </summary>
[Collection(IsolatedFixtureCollection.Name)]
public abstract class IsolationTestBase : IAsyncLifetime
{
    private IServiceScope _scope = null!;
    private IDisposable? _logContext;
    private ApiTestFixture _fixture = null!;
    protected ILogger Logger { get; }
    protected HttpClient HttpClient { get; private set; } = null!;
    protected ITestDatabaseService Database { get; private set; } = null!;

    protected IsolationTestBase() => Logger = LoggingExtension.ConfigureTestLogger();

    protected void SetBearerToken(string token) =>
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    protected void SetDefaultUserToken() => SetBearerToken(TestTokenFactory.Generate());

    protected static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response)
    {
        T? result = await response.Content.ReadFromJsonAsync<T>(TestJsonHelper.SerializerOptions).ConfigureAwait(false);
        return result!;
    }

    public async ValueTask InitializeAsync()
    {
        string testName = TestContext.Current.Test?.TestDisplayName ?? "<unknown>";
        Guid correlationId = Guid.NewGuid();

        _logContext = Serilog.Context.LogContext.Push(
            new Serilog.Core.Enrichers.PropertyEnricher("TestName", testName),
            new Serilog.Core.Enrichers.PropertyEnricher("CorrelationId", correlationId)
        );

        Logger.LogInformation("Test execution started: {TestName}", testName);

        _fixture = new ApiTestFixture();
        await _fixture.InitializeAsync().ConfigureAwait(false);

        HttpClient = _fixture.Factory.CreateClient();
        _scope = _fixture.Factory.Services.CreateScope();
        IServiceProvider serviceProvider = _scope.ServiceProvider;

        Database = serviceProvider.GetRequiredService<ITestDatabaseService>();

        Logger.LogInformation("Isolated fixture and services initialized successfully.");
    }

    public async ValueTask DisposeAsync()
    {
        Logger.LogInformation(TestLoggingEvents.TestLifecycle.TestFinished, "Tearing down isolated fixture.");
        _logContext?.Dispose();
        _scope?.Dispose();
        HttpClient?.Dispose();

        if (_fixture != null)
        {
            await _fixture.DisposeAsync().ConfigureAwait(false);
        }

        Logger.LogInformation("Isolated fixture torn down successfully.");
        GC.SuppressFinalize(this);
    }
}
