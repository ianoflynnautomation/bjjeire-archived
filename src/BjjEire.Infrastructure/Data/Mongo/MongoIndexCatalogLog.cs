// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using Microsoft.Extensions.Logging;

namespace BjjEire.Infrastructure.Data.Mongo;

internal static partial class MongoIndexCatalogLog
{
    [LoggerMessage(5106, LogLevel.Information,
        "Retired obsolete index {IndexName} on collection {CollectionName}")]
    internal static partial void ObsoleteIndexRetired(ILogger logger, string indexName, string collectionName);

    [LoggerMessage(5107, LogLevel.Debug,
        "Obsolete index {IndexName} on collection {CollectionName} not present; nothing to retire")]
    internal static partial void ObsoleteIndexAbsent(ILogger logger, string indexName, string collectionName);

    [LoggerMessage(5108, LogLevel.Warning,
        "Non-critical index {IndexName} on collection {CollectionName} could not be ensured; continuing in a degraded state")]
    internal static partial void NonCriticalIndexFailed(ILogger logger, string indexName, string collectionName, Exception ex);
}
