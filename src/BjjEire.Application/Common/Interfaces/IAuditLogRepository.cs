// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using System.Linq.Expressions;

using BjjEire.Domain.Entities.Auditing;

namespace BjjEire.Application.Common.Interfaces;

public interface IAuditLogRepository
{
    Task RecordAsync(AuditLogEntry entry, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLogEntry>> FindAsync(
        Expression<Func<AuditLogEntry, bool>> predicate,
        CancellationToken cancellationToken = default);
}
