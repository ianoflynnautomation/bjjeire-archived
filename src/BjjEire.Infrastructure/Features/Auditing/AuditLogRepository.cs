// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Interfaces;
using BjjEire.Domain.Entities.Auditing;

namespace BjjEire.Infrastructure.Features.Auditing;

public sealed class AuditLogRepository : IAuditLogRepository
{
    public const string CollectionName = "AuditLog";

    private readonly IMongoCollection<AuditLogEntry> _collection;

    public AuditLogRepository(IMongoDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);
        _collection = database.GetCollection<AuditLogEntry>(CollectionName);
    }

    public Task RecordAsync(AuditLogEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return _collection.InsertOneAsync(entry, options: null, cancellationToken);
    }

    public async Task<IReadOnlyList<AuditLogEntry>> FindAsync(
        Expression<Func<AuditLogEntry, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return await _collection.Find(predicate)
            .SortByDescending(e => e.TimestampUtc)
            .ToListAsync(cancellationToken);
    }
}
