// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Interfaces;
using BjjEire.Core.Common;
using BjjEire.Core.Interfaces;
using BjjEire.Core.Services;
using BjjEire.Infrastructure.Data.Mongo;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using MongoDB.Driver;

using Testcontainers.MongoDb;

using Xunit;

namespace BjjEire.Core.Factories;

public class CustomApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string MongoImage = "mongo:7.0";
    private const string MongoUsername = "testUserMongo";
    private const string MongoPassword = "testPassMongo";
    private const string MongoConnectionStringKey = "ConnectionStrings:Mongodb";
    private const string DefaultTestDatabaseName = "bjjworld_ft";

    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<CustomApiFactory> _fixtureLogger;

    private readonly MongoDbContainer _dbContainer = new MongoDbBuilder(MongoImage)
        .WithUsername(MongoUsername)
        .WithPassword(MongoPassword)
        .Build();
    public CustomApiFactory()
    {
        _loggerFactory = LoggerFactory.Create(builder => _ = builder
                .AddFilter("Microsoft", LogLevel.Warning)
                .AddFilter("System", LogLevel.Warning)
                .AddFilter(typeof(CustomApiFactory).FullName, LogLevel.Information)
                .AddDebug()
                .AddSimpleConsole(options =>
                {
                    options.IncludeScopes = false;
                    options.SingleLine = true;
                    options.TimestampFormat = "[FIXTURE HH:mm:ss] ";
                }));
        _fixtureLogger = _loggerFactory.CreateLogger<CustomApiFactory>();
        _fixtureLogger.LogInformation(TestLoggingEvents.Fixture.SetupStarting, "CustomApiFactory instance created.");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _fixtureLogger.LogInformation("Configuring WebHost for integration tests...");
        _ = builder.UseEnvironment("Development");


        _fixtureLogger.LogInformation(TestLoggingEvents.Fixture.AppConfigurationModifying, "Modifying app configuration for tests (MongoDB ConnectionString, RateLimiting).");
        _ = builder.ConfigureAppConfiguration((context, config) =>
        {
            string mongoConnectionString = _dbContainer.GetConnectionString();
            _fixtureLogger.LogInformation("Overriding MongoDB connection string with Testcontainer: {MongoConnectionString}", mongoConnectionString);
            _ = config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                { MongoConnectionStringKey, mongoConnectionString },
                {"RateLimitOptions:EnableRateLimiting", "false" },
                {"ReadOnlyMode:Enabled", "false" },
            });
        });

        _fixtureLogger.LogInformation(TestLoggingEvents.Fixture.TestServicesConfiguring, "Configuring test services (replacing MongoDB services, removing IHostedService instances).");
        _ = builder.ConfigureTestServices(services =>
        {
            _ = services.RemoveAll<IMongoClient>();
            _ = services.RemoveAll<IMongoDatabase>();
            _ = services.RemoveAll<IDatabaseContext>();
            _ = services.RemoveAll(typeof(IRepository<>));

            _ = services.AddSingleton<IMongoClient>(sp =>
            {
                MongoClientSettings clientSettings = MongoClientSettings.FromConnectionString(_dbContainer.GetConnectionString());
                return new MongoClient(clientSettings);
            });

            _ = services.AddScoped<IMongoDatabase>(sp =>
            {
                IMongoClient client = sp.GetRequiredService<IMongoClient>();
                MongoUrl mongoUrl = MongoUrl.Create(_dbContainer.GetConnectionString());
                string databaseName = string.IsNullOrWhiteSpace(mongoUrl.DatabaseName) ? DefaultTestDatabaseName : mongoUrl.DatabaseName;
                _fixtureLogger.LogDebug("Providing IMongoDatabase: {DatabaseName} from Testcontainer.", databaseName);
                return client.GetDatabase(databaseName);
            });

            _ = services.AddScoped<IDatabaseContext, MongoDBContext>();
            _ = services.AddScoped(typeof(IRepository<>), typeof(MongoRepository<>));

            _fixtureLogger.LogInformation("Removing all IHostedService implementations for test run.");
            _ = services.RemoveAll<IHostedService>();
            _ = services.AddScoped<ITestDatabaseService, TestDatabaseService>();

            _ = services.RemoveAll<IUriService>();
            _ = services.AddSingleton<IUriService, FakeUriService>();

            _ = services.RemoveAll<HybridCache>();
            _ = services.AddSingleton<HybridCache, NoOpHybridCache>();
        });
        _fixtureLogger.LogInformation("WebHost configuration for integration tests complete.");
    }

    public virtual async ValueTask InitializeAsync()
    {
        _fixtureLogger.LogInformation(TestLoggingEvents.Fixture.ContainerStarting, "Starting MongoDB Testcontainer ({MongoImage})...", MongoImage);
        await _dbContainer.StartAsync().ConfigureAwait(false);
        _fixtureLogger.LogInformation(TestLoggingEvents.Fixture.ContainerStarted, "MongoDB Testcontainer started. ConnectionString (check logs if sensitive): {MongoConnectionString}", _dbContainer.GetConnectionString());
        _fixtureLogger.LogInformation(TestLoggingEvents.Fixture.SetupComplete, "CustomApiFactory InitializeAsync complete.");
    }

    public override async ValueTask DisposeAsync()
    {
        _fixtureLogger.LogInformation(TestLoggingEvents.Fixture.TeardownStarting, "CustomApiFactory DisposeAsync starting...");
        _fixtureLogger.LogInformation(TestLoggingEvents.Fixture.ContainerStopping, "Stopping MongoDB Testcontainer...");
        await _dbContainer.DisposeAsync().ConfigureAwait(false);
        _fixtureLogger.LogInformation(TestLoggingEvents.Fixture.ContainerStopped, "MongoDB Testcontainer stopped.");
        _fixtureLogger.LogInformation(TestLoggingEvents.Fixture.TeardownComplete, "CustomApiFactory DisposeAsync complete.");
        _loggerFactory.Dispose();
        await base.DisposeAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }
}
