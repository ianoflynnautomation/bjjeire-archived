// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using System.Linq.Expressions;

using BjjEire.Domain.Entities;

namespace BjjEire.Application.Common.Interfaces;

public interface IRepository<T> where T : BaseEntity
{
    public IQueryable<T> Table { get; }

    public Task<T> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    public Task<T> GetOneAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);

    public Task<T> InsertAsync(T entity, CancellationToken cancellationToken = default);

    public Task<T> UpdateAsync(T entity, CancellationToken cancellationToken = default);

    public Task UpdateFieldAsync<TU>(string id, Expression<Func<T, TU>> expression, TU value, CancellationToken cancellationToken = default);

    public Task IncFieldAsync<TU>(string id, Expression<Func<T, TU>> expression, TU value, CancellationToken cancellationToken = default);

    public Task UpdateOneAsync(Expression<Func<T, bool>> filterexpression, UpdateBuilder<T> updateBuilder, CancellationToken cancellationToken = default);

    public Task<long> UpdateManyAsync(Expression<Func<T, bool>> filterexpression, UpdateBuilder<T> updateBuilder, CancellationToken cancellationToken = default);

    public Task AddToSetAsync<TU>(string id, Expression<Func<T, IEnumerable<TU>>> field, TU value, CancellationToken cancellationToken = default);

    public Task UpdateToSetAsync<TU, TZ>(string id, Expression<Func<T, IEnumerable<TU>>> field, Expression<Func<TU, TZ>> elemFieldMatch,
        TZ elemMatch, TU value, CancellationToken cancellationToken = default);

    public Task UpdateToSetAsync<TU>(string id, Expression<Func<T, IEnumerable<TU>>> field, Expression<Func<TU, bool>> elemFieldMatch,
        TU value, CancellationToken cancellationToken = default);

    public Task UpdateToSetAsync<TU>(Expression<Func<T, IEnumerable<TU>>> field, TU elemFieldMatch, TU value, CancellationToken cancellationToken = default);

    public Task PullFilterAsync<TU, TZ>(string id, Expression<Func<T, IEnumerable<TU>>> field, Expression<Func<TU, TZ>> elemFieldMatch,
        TZ elemMatch, CancellationToken cancellationToken = default);

    public Task PullFilterAsync<TU>(string id, Expression<Func<T, IEnumerable<TU>>> field, Expression<Func<TU, bool>> elemFieldMatch, CancellationToken cancellationToken = default);

    public Task PullAsync(string id, Expression<Func<T, IEnumerable<string>>> field, string element, CancellationToken cancellationToken = default);

    public Task<T> DeleteAsync(T entity, CancellationToken cancellationToken = default);

    public Task DeleteAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default);

    public Task DeleteManyAsync(Expression<Func<T, bool>> filterExpression, CancellationToken cancellationToken = default);

    public Task ClearAsync(CancellationToken cancellationToken = default);

    public IQueryable<TC> TableCollection<TC>() where TC : class;
}
