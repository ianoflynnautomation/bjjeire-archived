// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using System.Net.Http.Headers;

using BjjEire.Api.IntegrationTests.Fixtures;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Xunit;

namespace BjjEire.Api.IntegrationTests.TestBases;

/// <summary>
/// Sequential base for rate-limit tests. Each test method gets its own
/// <see cref="RateLimitApiTestFixture"/>, giving it a fresh API host with a fresh
/// in-memory rate-limit partition. The Mongo container is shared assembly-wide
/// (see <see cref="MongoDbTestContainerFixture"/>) — only the DB name is unique
/// per fixture. Tests run sequentially because rate-limit state is process-global
/// and concurrent runs would interfere.
/// </summary>
[Collection(IsolatedFixtureCollection.Name)]
public abstract class RateLimitSequentialIntegrationTestBase : IAsyncLifetime
{
    private IServiceScope _scope = null!;
    private IDisposable? _logContext;
    private RateLimitApiTestFixture _fixture = null!;
    protected ILogger Logger { get; }
    protected HttpClient HttpClient { get; private set; } = null!;
    protected ITestDatabaseService Database { get; private set; } = null!;

    protected RateLimitSequentialIntegrationTestBase() => Logger = LoggingExtension.ConfigureTestLogger();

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

        _fixture = new RateLimitApiTestFixture();
        await _fixture.InitializeAsync().ConfigureAwait(false);

        HttpClient = _fixture.Factory.CreateClient();
        _scope = _fixture.Factory.Services.CreateScope();

        Database = _scope.ServiceProvider.GetRequiredService<ITestDatabaseService>();

        Logger.LogInformation("Rate limit isolated fixture and services initialized successfully.");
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

        Logger.LogInformation("Rate limit isolated fixture torn down successfully.");
        GC.SuppressFinalize(this);
    }
}
