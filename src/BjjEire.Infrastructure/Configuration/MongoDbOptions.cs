// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

namespace BjjEire.Infrastructure.Configuration;

public sealed class MongoDbOptions
{
    public const string SectionName = "MongoDb";

    public int MaxConnectionPoolSize { get; init; } = 100;
    public int ServerSelectionTimeoutSeconds { get; init; } = 5;
    public int ConnectTimeoutSeconds { get; init; } = 10;
    public int SocketTimeoutSeconds { get; init; } = 30;
    public bool EnableCompression { get; init; } = true;
}
