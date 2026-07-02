// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Infrastructure.Data.Mongo;

namespace BjjEire.Seeder;

internal static class DatabaseFactory
{
    internal static IMongoDatabase Build()
    {
        IConfigurationRoot config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddEnvironmentVariables()
            .Build();

        string? connectionString = config.GetConnectionString("Mongodb");
        if (string.IsNullOrWhiteSpace(connectionString) ||
            !connectionString.StartsWith("mongodb", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "MongoDB connection string not configured. Set the ConnectionStrings__Mongodb " +
                "environment variable (e.g. in .env or docker-compose). " +
                "Example: mongodb://localhost:27017/bjjeire");
        }

        string dbName = MongoUrl.Create(connectionString).DatabaseName;
        if (string.IsNullOrWhiteSpace(dbName))
            throw new InvalidOperationException(
                "Database name must be included in the connection string. " +
                "Example: mongodb://localhost:27017/bjjeire");

        // Shared with the API host so both processes serialize documents identically.
        MongoConventions.Register();

        // MongoClient owns the connection pool and must remain alive for the process lifetime — do not dispose.
#pragma warning disable CA2000
        return new MongoClient(connectionString).GetDatabase(dbName);
#pragma warning restore CA2000
    }
}
