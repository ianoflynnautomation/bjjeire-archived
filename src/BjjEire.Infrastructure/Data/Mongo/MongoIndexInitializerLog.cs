// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using Microsoft.Extensions.Logging;

namespace BjjEire.Infrastructure.Data.Mongo;

internal static partial class MongoIndexInitializerLog
{
    [LoggerMessage(5103, LogLevel.Debug,
        "Ensured index {IndexName} on collection {CollectionName}")]
    internal static partial void IndexEnsured(ILogger logger, string indexName, string collectionName);

    [LoggerMessage(5104, LogLevel.Information,
        "All MongoDB application indexes ensured")]
    internal static partial void AllIndexesEnsured(ILogger logger);

    [LoggerMessage(5105, LogLevel.Error,
        "Failed to ensure MongoDB application indexes at startup")]
    internal static partial void EnsureFailed(ILogger logger, Exception ex);
}
