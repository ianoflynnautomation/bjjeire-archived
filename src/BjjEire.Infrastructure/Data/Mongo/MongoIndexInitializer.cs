// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using Microsoft.Extensions.Logging;

namespace BjjEire.Infrastructure.Data.Mongo;

public sealed class MongoIndexInitializer(
    IMongoDatabase database,
    ILogger<MongoIndexInitializer> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await MongoIndexCatalog.EnsureAllAsync(
                database,
                onIndexEnsured: (collection, index) =>
                    MongoIndexInitializerLog.IndexEnsured(logger, index, collection),
                logger: logger,
                cancellationToken: cancellationToken);

            MongoIndexInitializerLog.AllIndexesEnsured(logger);
        }
        catch (MongoException ex)
        {
            MongoIndexInitializerLog.EnsureFailed(logger, ex);
            throw;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
