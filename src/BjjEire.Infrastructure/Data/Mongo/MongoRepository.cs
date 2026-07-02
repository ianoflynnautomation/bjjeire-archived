// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.


using BjjEire.Application.Common;
using BjjEire.Application.Common.Exceptions;
using BjjEire.Application.Common.Interfaces;
using BjjEire.Domain.Entities;
using BjjEire.Domain.Entities.Auditing;
using BjjEire.Domain.Enums;

using Microsoft.Extensions.Logging;

namespace BjjEire.Infrastructure.Data.Mongo;

public class MongoRepository<T> : IRepository<T> where T : BaseEntity
{
    private const string BulkUpdateGuidanceMessage =
        "Empty 'id' is not allowed on per-document operations. " +
        "For collection-wide bulk updates use UpdateManyAsync(filterExpression, updateBuilder) " +
        "or DeleteManyAsync(filterExpression) with an explicit filter.";

    private readonly IAuditInfoProvider _auditInfoProvider;
    private readonly IAuditLogRepository? _auditLog;
    private readonly ILogger<MongoRepository<T>> _logger;

    public IMongoCollection<T> Collection { get; }

    protected IMongoDatabase Database { get; }

    public MongoRepository(
        IMongoDatabase database,
        IAuditInfoProvider auditInfoProvider,
        ILogger<MongoRepository<T>> logger,
        IAuditLogRepository? auditLog = null)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(auditInfoProvider);
        ArgumentNullException.ThrowIfNull(logger);

        Database = database;
        _auditInfoProvider = auditInfoProvider;
        _auditLog = auditLog;
        _logger = logger;
        Collection = Database.GetCollection<T>(MongoCollectionNaming.For<T>());
    }

    public virtual Task<T> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        Collection.Find(e => e.Id == id).FirstOrDefaultAsync(cancellationToken);

    public virtual Task<T> GetOneAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) =>
        Collection.Find(predicate).FirstOrDefaultAsync(cancellationToken);

    public virtual async Task<T> InsertAsync(T entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        entity.CreatedOnUtc = _auditInfoProvider.GetCurrentDateTime();
        entity.CreatedBy = _auditInfoProvider.GetCurrentUser();
        StampExpiry(entity);
        await Collection.InsertOneAsync(entity, cancellationToken: cancellationToken);
        return entity;
    }

    public virtual async Task<T> UpdateAsync(T entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        long expectedVersion = entity.Version;
        entity.UpdatedOnUtc = _auditInfoProvider.GetCurrentDateTime();
        entity.UpdatedBy = _auditInfoProvider.GetCurrentUser();
        entity.Version = expectedVersion + 1;
        StampExpiry(entity);

        FilterDefinition<T> filter = Builders<T>.Filter.Eq(x => x.Id, entity.Id)
            & VersionMatch(expectedVersion);

        ReplaceOneResult result = await Collection.ReplaceOneAsync(filter, entity,
            new ReplaceOptions { IsUpsert = false }, cancellationToken);

        // MatchedCount 0 means either the id is gone or another writer advanced
        // the version since we loaded it — either way, an optimistic conflict.
        if (result.IsAcknowledged && result.MatchedCount == 0)
        {
            MongoRepositoryLog.ConcurrencyConflict(_logger, entity.Id, typeof(T).Name);
            throw new ConcurrencyException($"Concurrency conflict updating entity with ID {entity.Id}.");
        }

        return entity;
    }

    // Documents written before versioning existed have no version field, and a
    // {version: 0} query does not match a missing field — so on the first update
    // of a legacy document treat "absent" as version 0.
    private static FilterDefinition<T> VersionMatch(long expectedVersion) =>
        expectedVersion == 0
            ? Builders<T>.Filter.Or(
                Builders<T>.Filter.Eq(x => x.Version, 0L),
                Builders<T>.Filter.Exists(x => x.Version, false))
            : Builders<T>.Filter.Eq(x => x.Version, expectedVersion);

    // For entities that opt in via IExpiringEntity, recompute ExpiresAt from
    // their domain rule. Keeps the TTL field in sync with EndDate changes.
    private static void StampExpiry(T entity)
    {
        if (entity is IExpiringEntity expiring)
            expiring.ExpiresAt = expiring.ComputeExpiresAt();
    }

    public virtual async Task UpdateFieldAsync<TU>(string id, Expression<Func<T, TU>> expression, TU value, CancellationToken cancellationToken = default)
    {
        RequireId(id);
        FilterDefinition<T> filter = Builders<T>.Filter.Eq(x => x.Id, id);
        UpdateDefinition<T> update = Builders<T>.Update
            .Set(x => x.UpdatedOnUtc, _auditInfoProvider.GetCurrentDateTime())
            .Set(x => x.UpdatedBy, _auditInfoProvider.GetCurrentUser())
            .Set(expression, value);

        _ = await Collection.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);
    }

    public virtual async Task IncFieldAsync<TU>(string id, Expression<Func<T, TU>> expression, TU value, CancellationToken cancellationToken = default)
    {
        RequireId(id);
        FilterDefinition<T> filter = Builders<T>.Filter.Eq(x => x.Id, id);
        UpdateDefinition<T> update = Builders<T>.Update.Inc(expression, value);

        _ = await Collection.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);
    }

    public virtual async Task UpdateOneAsync(Expression<Func<T, bool>> filterexpression,
        UpdateBuilder<T> updateBuilder, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(updateBuilder);
        _ = updateBuilder.Set(x => x.UpdatedOnUtc, _auditInfoProvider.GetCurrentDateTime());
        _ = updateBuilder.Set(x => x.UpdatedBy, _auditInfoProvider.GetCurrentUser());
        UpdateDefinition<T> update = Builders<T>.Update.Combine(updateBuilder.Fields);
        _ = await Collection.UpdateOneAsync(filterexpression, update, cancellationToken: cancellationToken);
    }

    public virtual async Task<long> UpdateManyAsync(Expression<Func<T, bool>> filterexpression,
        UpdateBuilder<T> updateBuilder, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(updateBuilder);
        _ = updateBuilder.Set(x => x.UpdatedOnUtc, _auditInfoProvider.GetCurrentDateTime());
        _ = updateBuilder.Set(x => x.UpdatedBy, _auditInfoProvider.GetCurrentUser());
        UpdateDefinition<T> update = Builders<T>.Update.Combine(updateBuilder.Fields);
        UpdateResult result = await Collection.UpdateManyAsync(filterexpression, update, cancellationToken: cancellationToken);
        long modified = result.IsAcknowledged ? result.ModifiedCount : 0;
        await RecordAuditAsync(AuditAction.UpdateMany, modified, null, null, cancellationToken);
        return modified;
    }

    public virtual async Task AddToSetAsync<TU>(string id, Expression<Func<T, IEnumerable<TU>>> field, TU value, CancellationToken cancellationToken = default)
    {
        RequireId(id);
        FilterDefinition<T> filter = Builders<T>.Filter.Eq(x => x.Id, id);
        UpdateDefinition<T> update = WithAudit(Builders<T>.Update.AddToSet(field, value));

        _ = await Collection.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);
    }

    public virtual async Task UpdateToSetAsync<TU, TZ>(string id, Expression<Func<T, IEnumerable<TU>>> field,
        Expression<Func<TU, TZ>> elemFieldMatch, TZ elemMatch, TU value, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(field);
        RequireId(id);

        FilterDefinition<T> filter = Builders<T>.Filter.Eq(x => x.Id, id)
                     & Builders<T>.Filter.ElemMatch(field, Builders<TU>.Filter.Eq(elemFieldMatch, elemMatch));

        UpdateDefinition<T> update = WithAudit(Builders<T>.Update.Set($"{GetMemberName(field)}.$", value));

        _ = await Collection.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);
    }

    public virtual async Task UpdateToSetAsync<TU>(string id, Expression<Func<T, IEnumerable<TU>>> field,
        Expression<Func<TU, bool>> elemFieldMatch, TU value, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(field);
        RequireId(id);

        FilterDefinition<T> filter = Builders<T>.Filter.Eq(x => x.Id, id)
                                   & Builders<T>.Filter.ElemMatch(field, elemFieldMatch);

        UpdateDefinition<T> update = WithAudit(Builders<T>.Update.Set($"{GetMemberName(field)}.$", value));

        _ = await Collection.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);
    }

    public virtual async Task UpdateToSetAsync<TU>(Expression<Func<T, IEnumerable<TU>>> field, TU elemFieldMatch, TU value, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(field);

        // Collection-wide bulk update: in every doc whose array contains elemFieldMatch, replace that element with value.
        FilterDefinition<T> filter = Builders<T>.Filter.AnyEq(field, elemFieldMatch);
        UpdateDefinition<T> update = WithAudit(Builders<T>.Update.Set($"{GetMemberName(field)}.$", value));

        _ = await Collection.UpdateManyAsync(filter, update, cancellationToken: cancellationToken);
    }

    public virtual async Task PullFilterAsync<TU, TZ>(string id, Expression<Func<T, IEnumerable<TU>>> field,
        Expression<Func<TU, TZ>> elemFieldMatch, TZ elemMatch, CancellationToken cancellationToken = default)
    {
        RequireId(id);
        FilterDefinition<T> filter = Builders<T>.Filter.Eq(x => x.Id, id);
        UpdateDefinition<T> update = WithAudit(Builders<T>.Update.PullFilter(field, Builders<TU>.Filter.Eq(elemFieldMatch, elemMatch)));

        _ = await Collection.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);
    }

    public virtual async Task PullFilterAsync<TU>(string id, Expression<Func<T, IEnumerable<TU>>> field,
        Expression<Func<TU, bool>> elemFieldMatch, CancellationToken cancellationToken = default)
    {
        RequireId(id);
        FilterDefinition<T> filter = Builders<T>.Filter.Eq(x => x.Id, id);
        UpdateDefinition<T> update = WithAudit(Builders<T>.Update.PullFilter(field, elemFieldMatch));

        _ = await Collection.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);
    }

    public virtual async Task PullAsync(string id, Expression<Func<T, IEnumerable<string>>> field, string element, CancellationToken cancellationToken = default)
    {
        RequireId(id);
        FilterDefinition<T> filter = Builders<T>.Filter.Eq(x => x.Id, id);
        UpdateDefinition<T> update = WithAudit(Builders<T>.Update.Pull(field, element));

        _ = await Collection.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);
    }

    public virtual async Task<T> DeleteAsync(T entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        FilterDefinition<T> filter = Builders<T>.Filter.Eq(e => e.Id, entity.Id);
        DeleteResult result = await Collection.DeleteOneAsync(filter, cancellationToken);

        if (result.IsAcknowledged && result.DeletedCount == 0)
        {
            MongoRepositoryLog.ConcurrencyConflict(_logger, entity.Id, typeof(T).Name);
            throw new ConcurrencyException($"Concurrency conflict for entity with ID {entity.Id}.");
        }

        await RecordAuditAsync(AuditAction.Delete, AffectedOf(result), entity.Id, null, cancellationToken);
        return entity;
    }

    public virtual async Task DeleteAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entities);
        List<string> ids = entities.Select(e => e.Id).ToList();
        if (ids.Count == 0)
            return;
        FilterDefinition<T> filter = Builders<T>.Filter.In(e => e.Id, ids);
        DeleteResult result = await Collection.DeleteManyAsync(filter, cancellationToken);
        await RecordAuditAsync(AuditAction.DeleteMany, AffectedOf(result), null, ids, cancellationToken);
    }

    public virtual async Task DeleteManyAsync(Expression<Func<T, bool>> filterExpression, CancellationToken cancellationToken = default)
    {
        DeleteResult result = await Collection.DeleteManyAsync(filterExpression, cancellationToken);
        await RecordAuditAsync(AuditAction.DeleteMany, AffectedOf(result), null, null, cancellationToken);
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        DeleteResult result = await Collection.DeleteManyAsync(Builders<T>.Filter.Empty, cancellationToken);
        await RecordAuditAsync(AuditAction.Clear, AffectedOf(result), null, null, cancellationToken);
    }

    private static long AffectedOf(DeleteResult result) => result.IsAcknowledged ? result.DeletedCount : 0;

    // Best-effort: a failure to write the trail must not fail the data operation
    // itself, but it is logged at Error so it is never silently lost.
    private async Task RecordAuditAsync(
        AuditAction action, long affectedCount, string? entityId,
        IReadOnlyList<string>? entityIds, CancellationToken cancellationToken)
    {
        if (_auditLog is null)
            return;

        try
        {
            await _auditLog.RecordAsync(new AuditLogEntry
            {
                Action = action,
                EntityType = typeof(T).Name,
                EntityId = entityId,
                EntityIds = entityIds,
                AffectedCount = affectedCount,
                Actor = _auditInfoProvider.GetCurrentUser(),
                CorrelationId = _auditInfoProvider.GetCorrelationId(),
                TimestampUtc = _auditInfoProvider.GetCurrentDateTime(),
            }, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            MongoRepositoryLog.AuditRecordFailed(_logger, ex, action.ToString(), typeof(T).Name, affectedCount);
        }
    }

    public virtual IQueryable<T> Table => Collection.AsQueryable();

    public virtual IQueryable<TC> TableCollection<TC>() where TC : class => Database.GetCollection<TC>(MongoCollectionNaming.For<T>()).AsQueryable();

    private static void RequireId(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException(BulkUpdateGuidanceMessage, nameof(id));
    }

    private UpdateDefinition<T> WithAudit(UpdateDefinition<T> update) =>
        Builders<T>.Update.Combine(
            update,
            Builders<T>.Update.Set(x => x.UpdatedOnUtc, _auditInfoProvider.GetCurrentDateTime()),
            Builders<T>.Update.Set(x => x.UpdatedBy, _auditInfoProvider.GetCurrentUser()));

    private static string GetMemberName<TField>(Expression<Func<T, TField>> expression)
    {
        if (expression.Body is MemberExpression member)
            return member.Member.Name;
        throw new ArgumentException($"Expression must select a member directly (got {expression.Body.NodeType}).", nameof(expression));
    }
}
