// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Repository.SqlServer;
using Microsoft.Data.SqlClient;
using Xunit;

namespace AnointedAutomation.Repository.SqlServer.Tests
{
    /// <summary>
    /// Covers the keyset paging stability guard in <see cref="SqlServerRepository{T}"/>.
    /// </summary>
    public class SqlServerRepositoryKeysetGuardTests
    {
        /// <summary>Proves a composite-key entity is rejected by GetPageAfterAsync because the single-column boundary predicate would be unstable.</summary>
        [Fact]
        public async Task GetPageAfterAsync_CompositeKey_ThrowsArgumentException()
        {
            SqlServerRepository<CompositeEntity> repository = new SqlServerRepository<CompositeEntity>(new FakeHelper());

            await Assert.ThrowsAsync<ArgumentException>(() => repository.GetPageAfterAsync(null, "Number", false, 1, 2));
        }

        /// <summary>Proves a non-key orderBy is rejected by GetPageAfterAsync because every key column would remain as a tie-breaker.</summary>
        [Fact]
        public async Task GetPageAfterAsync_NonKeyOrderBy_ThrowsArgumentException()
        {
            SqlServerRepository<PagingEntity> repository = new SqlServerRepository<PagingEntity>(new FakeHelper());

            await Assert.ThrowsAsync<ArgumentException>(() => repository.GetPageAfterAsync(null, "Value", false, "x", 2));
        }

        /// <summary>Proves a single-key entity with its sole key as orderBy is accepted and does not throw before querying.</summary>
        [Fact]
        public async Task GetPageAfterAsync_SingleKey_Accepted()
        {
            SqlServerRepository<PagingEntity> repository = new SqlServerRepository<PagingEntity>(new FakeHelper());

            IReadOnlyList<PagingEntity> result = await repository.GetPageAfterAsync(null, "Id", false, 0, 2);

            Assert.NotNull(result);
        }

        private sealed class FakeHelper : ISqlServerHelper
        {
            public SqlConnection Connection => throw new NotImplementedException();
            public string? ConnectionString { get; set; }
            public Task<bool> AnyAsync<T>(string? whereSql = null, params object?[] parameters) where T : class => Task.FromResult(false);
            public Task<SqlTransaction> BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public void Close() => throw new NotImplementedException();
            public Task CommitAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
            public Task<int> CountAsync<T>(string? whereSql = null, params object?[] parameters) where T : class => Task.FromResult(0);
            public Task<bool> DeleteAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class => Task.FromResult(false);
            public Task<bool> DeleteAsync<T>(object keyValue, CancellationToken cancellationToken = default) where T : class => Task.FromResult(false);
            public void Dispose() => throw new NotImplementedException();
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
            public Task<int> ExecuteAsync(string sql, params object?[] parameters) => Task.FromResult(0);
            public Task<bool> ExistsAsync<T>(string whereSql, params object?[] parameters) where T : class => Task.FromResult(false);
            public Task<T?> GetAsync<T>(IReadOnlyDictionary<string, object?> keyValues, CancellationToken cancellationToken = default) where T : class => Task.FromResult<T?>(null);
            public Task<T?> GetByIdAsync<T>(object keyValue, CancellationToken cancellationToken = default) where T : class => Task.FromResult<T?>(null);
            public Task<IReadOnlyList<string>> GetColumnNamesAsync(string table, string? schema = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
            public Task<IReadOnlyList<string>> GetTableNamesAsync(string? schema = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
            public Task<T> InsertAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class => Task.FromResult(entity);
            public Task<T> InsertOrUpdateAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class => Task.FromResult(entity);
            public Task OpenAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task<List<T>> QueryAsync<T>(string sql, Func<SqlDataReader, T> map, CancellationToken cancellationToken = default, params object?[] parameters) => Task.FromResult(new List<T>());
            public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task RollbackToSavepointAsync(string savepointName, CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task SaveTransactionAsync(string savepointName, CancellationToken cancellationToken = default) => Task.CompletedTask;
            public IAsyncEnumerable<T> StreamAsync<T>(string sql, Func<SqlDataReader, T> map, int maxRows, int timeoutSeconds, CancellationToken cancellationToken = default, params object?[] parameters) => throw new NotImplementedException();
            public Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default) => Task.FromResult(true);
            public Task<bool> TryInsertAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class => Task.FromResult(true);
            public Task<bool> UpdateAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class => Task.FromResult(false);
        }
    }
}