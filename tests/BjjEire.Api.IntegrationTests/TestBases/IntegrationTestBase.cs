// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using System.Net.Http.Headers;

using BjjEire.Api.IntegrationTests.Fixtures;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Serilog.Context;
using Serilog.Core.Enrichers;

using Xunit;

namespace BjjEire.Api.IntegrationTests.TestBases;

public abstract class ApiIntegrationTestBase : IAsyncLifetime
{
    private readonly IServiceScope _scope;
    private IDisposable? _logContext;
    protected ILogger Logger { get; }
    protected HttpClient HttpClient { get; }
    protected ITestDatabaseService Database { get; }

    protected ApiIntegrationTestBase(ApiTestFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);

        HttpClient = fixture.Factory.CreateClient();
        Logger = LoggingExtension.ConfigureTestLogger();

        _scope = fixture.Factory.Services.CreateScope();
        Database = _scope.ServiceProvider.GetRequiredService<ITestDatabaseService>();
    }

    protected void SetBearerToken(string token) =>
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    protected void SetDefaultUserToken() => SetBearerToken(TestTokenFactory.Generate());

    protected static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response)
    {
        T? result = await response.Content.ReadFromJsonAsync<T>(TestJsonHelper.SerializerOptions).ConfigureAwait(false);
        return result!;
    }

    public virtual ValueTask InitializeAsync()
    {
        string testName = TestContext.Current.Test?.TestDisplayName ?? "<unknown>";
        Guid correlationId = Guid.NewGuid();

        _logContext = LogContext.Push(
            new PropertyEnricher("TestName", testName),
            new PropertyEnricher("CorrelationId", correlationId)
        );

        Logger.LogInformation(TestLoggingEvents.TestLifecycle.TestStarted,
            "Test execution started: {TestName} | CorrelationId: {CorrelationId}", testName, correlationId);

        Logger.LogInformation("Clearing database for test...");
        return new ValueTask(Database.ClearCollectionsAsync());
    }

    public virtual ValueTask DisposeAsync()
    {
        Logger.LogInformation(TestLoggingEvents.TestLifecycle.TestFinished, "Test execution scope finished.");

        _logContext?.Dispose();
        _scope.Dispose();
        HttpClient.Dispose();

        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    protected static Task AssertValidationErrorAsync(HttpResponseMessage response, params (string Field, string? ErrorCode, string? MessageContains)[] expectedErrors) =>
        HttpResponseAssertions.AssertValidationErrorAsync(response, expectedErrors);
}
