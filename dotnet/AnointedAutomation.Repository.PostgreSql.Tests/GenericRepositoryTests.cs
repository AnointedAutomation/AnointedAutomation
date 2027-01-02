// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Repository.PostgreSql;
using Moq;
using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Data;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.PostgreSql.Tests
{
    /// <summary>
    /// Tests for <see cref="GenericRepository{T}"/> using a mocked helper so SQL construction and parameter binding
    /// can be asserted without a live PostgreSQL server.
    /// </summary>
    public class GenericRepositoryTests
    {
        [Fact]
        public async Task AddAsync_InsertsAndReadsBackKey()
        {
            (GenericRepository<TestEntity> repo, SqlCapture capture) = CreateAddCaptureRepo();
            TestEntity entity = new TestEntity { Name = "alpha" };
            TestEntity result = await repo.AddAsync(entity);

            Assert.Same(entity, result);
            Assert.Equal(42, entity.Id);
            Assert.NotNull(capture.Value);
            Assert.Contains("INSERT INTO", capture.Value);
            Assert.Contains("RETURNING", capture.Value);
        }

        /// <summary>Proves that a default (zero) key is omitted from the insert so a serial or identity column is not sent as 0.</summary>
        [Fact]
        public async Task AddAsync_SkipsDefaultSerialKey()
        {
            (GenericRepository<TestEntity> repo, SqlCapture capture) = CreateAddCaptureRepo();
            await repo.AddAsync(new TestEntity { Name = "alpha" });

            Assert.NotNull(capture.Value);
            Assert.Contains("INSERT INTO", capture.Value);
            Assert.DoesNotContain("(\"Id\"", capture.Value);
        }


        [Fact]
        public async Task AddRangeAsync_ReturnsCount()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            Mock<IPostgreSqlTransaction> transaction = new Mock<IPostgreSqlTransaction>(MockBehavior.Strict);
            transaction.Setup(t => t.ExecuteScalarAsync<object>(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((object)1);
            transaction.Setup(t => t.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            transaction.Setup(t => t.DisposeAsync()).Returns(ValueTask.CompletedTask);
            helper.Setup(h => h.BeginTransactionAsync(It.IsAny<IsolationLevel>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(transaction.Object);

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            int count = await repo.AddRangeAsync(new[] { new TestEntity(), new TestEntity() });

            Assert.Equal(2, count);
        }

        [Fact]
        public void Constructor_EmptyTableName_ThrowsArgumentException()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            Assert.Throws<ArgumentException>(() => new GenericRepository<TestEntity>(helper.Object, string.Empty));
        }

        [Fact]
        public void Constructor_MissingKeyProperty_ThrowsArgumentException()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            Assert.Throws<ArgumentException>(() => new GenericRepository<NoKeyEntity>(helper.Object, "t"));
        }

        [Fact]
        public void Constructor_NullHelper_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new GenericRepository<TestEntity>(null!, "t"));
        }

        [Fact]
        public async Task CountAsync_NoFilter_BuildsCountQuery()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            string? capturedSql = null;
            helper.Setup(h => h.ExecuteScalarAsync<object>(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, IEnumerable<PgParameter>, CancellationToken>((sql, parameters, ct) => capturedSql = sql)
                .ReturnsAsync((object)7);

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            long count = await repo.CountAsync();

            Assert.Equal(7, count);
            Assert.NotNull(capturedSql);
            Assert.Equal("SELECT count(*) FROM \"items\"", capturedSql);
        }

        [Fact]
        public async Task CountAsync_WithWhere_PassesThroughFilter()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            string? capturedSql = null;
            IEnumerable<PgParameter>? capturedParams = null;
            helper.Setup(h => h.ExecuteScalarAsync<object>(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, IEnumerable<PgParameter>, CancellationToken>((sql, parameters, ct) =>
                {
                    capturedSql = sql;
                    capturedParams = parameters;
                })
                .ReturnsAsync((object)3);

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            PgParameter parameter = new PgParameter("p0", NpgsqlDbType.Integer, 5);
            long count = await repo.CountAsync("name = @p0", new[] { parameter });

            Assert.Equal(3, count);
            Assert.NotNull(capturedSql);
            Assert.Contains("WHERE name = @p0", capturedSql);
            Assert.NotNull(capturedParams);
        }

        [Fact]
        public async Task DeleteAsync_WithConcurrencyAndVersion_MatchesVersion()
        {
            var (repo, capture) = CreateNonQueryCaptureRepo();
            int affected = await repo.DeleteAsync(9, version: 3, useConcurrency: true);

            Assert.Equal(1, affected);
            Assert.NotNull(capture.Value);
            Assert.Equal("DELETE FROM \"items\" WHERE \"Id\" = @p0 AND \"Version\" = @p1", capture.Value);
        }

        /// <summary>Proves a version-guarded delete rejects a null version instead of deleting without a guard.</summary>
        [Fact]
        public async Task DeleteAsync_WithConcurrency_NullVersion_Throws()
        {
            var (repo, _) = CreateNonQueryCaptureRepo();

            await Assert.ThrowsAsync<ArgumentNullException>(() => repo.DeleteAsync(9, version: null, useConcurrency: true));
        }

        [Fact]
        public async Task DeleteAsync_WithoutConcurrency_DeletesByKey()
        {
            var (repo, capture) = CreateNonQueryCaptureRepo();
            int affected = await repo.DeleteAsync(9);

            Assert.Equal(1, affected);
            Assert.NotNull(capture.Value);
            Assert.Equal("DELETE FROM \"items\" WHERE \"Id\" = @p0", capture.Value);
        }

        [Fact]
        public async Task ExistsAsync_ReturnsTrueWhenRowFound()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            helper.Setup(h => h.ExecuteScalarAsync<object>(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((object)1);

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            bool exists = await repo.ExistsAsync(9);

            Assert.True(exists);
        }

        /// <summary>Proves that get-only computed properties are excluded from the selected columns.</summary>
        [Fact]
        public async Task GetByIdAsync_ExcludesGetOnlyProperties()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            string? capturedSql = null;
            helper.Setup(h => h.QueryFirstOrDefaultAsync<GetOnlyEntity>(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<Func<NpgsqlDataReader, int[], GetOnlyEntity>>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, IReadOnlyList<string>, Func<NpgsqlDataReader, int[], GetOnlyEntity>, IEnumerable<PgParameter>, CancellationToken>((sql, columns, map, parameters, ct) => capturedSql = sql)
                .ReturnsAsync((GetOnlyEntity?)null);

            GenericRepository<GetOnlyEntity> repo = new GenericRepository<GetOnlyEntity>(helper.Object, "items");
            await repo.GetByIdAsync(1);

            Assert.NotNull(capturedSql);
            Assert.DoesNotContain("Computed", capturedSql);
        }

        [Fact]
        public async Task GetByIdAsync_ReturnsMappedEntity()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            string? capturedSql = null;
            TestEntity expected = new TestEntity { Id = 9, Name = "found" };
            helper.Setup(h => h.QueryFirstOrDefaultAsync<TestEntity>(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<Func<NpgsqlDataReader, int[], TestEntity>>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, IReadOnlyList<string>, Func<NpgsqlDataReader, int[], TestEntity>, IEnumerable<PgParameter>, CancellationToken>((sql, columns, map, parameters, ct) => capturedSql = sql)
                .ReturnsAsync(expected);

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            TestEntity? result = await repo.GetByIdAsync(9);

            Assert.Same(expected, result);
            Assert.NotNull(capturedSql);
            Assert.Contains("WHERE \"Id\" = @p0 LIMIT 1", capturedSql);
        }


        [Fact]
        public async Task GetPagedAsync_AscendingFirstPage_OmitsWhere()
        {
            var (repo, capture) = CreateQueryCaptureRepo();
            List<TestEntity> page = await repo.GetPagedAsync(5);

            Assert.Empty(page);
            Assert.NotNull(capture.Value);
            Assert.Equal("SELECT \"Id\" AS \"Id\", \"Name\" AS \"Name\", \"Version\" AS \"Version\" FROM \"items\" ORDER BY \"Id\" ASC LIMIT @p0", capture.Value);
        }

        [Fact]
        public async Task GetPagedAsync_AscendingWithAfter_AddsGreaterThan()
        {
            var (repo, capture) = CreateQueryCaptureRepo();
            await repo.GetPagedAsync(5, after: 10);

            Assert.NotNull(capture.Value);
            Assert.Contains("WHERE \"Id\" > @p0", capture.Value);
            Assert.Contains("ORDER BY \"Id\" ASC LIMIT @p1", capture.Value);
        }

        [Fact]
        public async Task GetPagedAsync_Descending_UsesLessThanAndDesc()
        {
            var (repo, capture) = CreateQueryCaptureRepo();
            await repo.GetPagedAsync(5, after: 10, descending: true);

            Assert.NotNull(capture.Value);
            Assert.Contains("WHERE \"Id\" < @p0", capture.Value);
            Assert.Contains("ORDER BY \"Id\" DESC LIMIT @p1", capture.Value);
        }

        [Fact]
        public async Task Helper_QuoteIdentifier_DoublesEmbeddedQuotes()
        {
            await using PostgreSqlHelper helper = new PostgreSqlHelper("Host=localhost;Database=test;");
            Assert.Equal("\"a\"\"b\"", helper.QuoteIdentifier("a\"b"));
        }

        [Fact]
        public void TableName_QuotesSchemaAndTable_WithEmbeddedQuotes()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "My\"Table", "my\"schema");
            Assert.Equal("\"my\"\"schema\".\"My\"\"Table\"", repo.TableName);
        }


        [Fact]
        public async Task TryInsertAsync_WhenDuplicate_ReturnsFalse()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            helper.Setup(h => h.ExecuteScalarAsync<object>(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((object?)null);

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            bool inserted = await repo.TryInsertAsync(new TestEntity());

            Assert.False(inserted);
        }

        [Fact]
        public async Task TryInsertAsync_WhenInserted_ReturnsTrueAndSetsKey()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            string? capturedSql = null;
            helper.Setup(h => h.ExecuteScalarAsync<object>(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, IEnumerable<PgParameter>, CancellationToken>((sql, parameters, ct) => capturedSql = sql)
                .ReturnsAsync((object)77);

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            TestEntity entity = new TestEntity { Name = "dup?" };
            bool inserted = await repo.TryInsertAsync(entity);

            Assert.True(inserted);
            Assert.Equal(77, entity.Id);
            Assert.NotNull(capturedSql);
            Assert.Contains("ON CONFLICT (\"Id\") DO NOTHING RETURNING \"Id\"", capturedSql);
        }

        /// <summary>Proves a versioned update increments the Version column in the SET and matches the old version in the WHERE.</summary>
        [Fact]
        public async Task UpdateAsync_WithConcurrency_IncrementsVersionInSet()
        {
            var (repo, capture) = CreateNonQueryCaptureRepo();
            int affected = await repo.UpdateAsync(new TestEntity { Id = 9, Name = "new", Version = 2 }, useConcurrency: true);

            Assert.Equal(1, affected);
            Assert.NotNull(capture.Value);
            Assert.Contains("\"Version\" = \"Version\" + 1", capture.Value);
            Assert.Contains("AND \"Version\" = @p2", capture.Value);
            Assert.DoesNotContain("\"Version\" = @p1", capture.Value);
        }

        [Fact]
        public async Task UpdateAsync_WithConcurrency_MatchesVersion()
        {
            var (repo, capture) = CreateNonQueryCaptureRepo();
            int affected = await repo.UpdateAsync(new TestEntity { Id = 9, Name = "new", Version = 2 }, useConcurrency: true);

            Assert.Equal(1, affected);
            Assert.NotNull(capture.Value);
            Assert.Contains("AND \"Version\" = @p2", capture.Value);
        }

        /// <summary>Proves an entity without a Version property fails instead of updating without a guard.</summary>
        [Fact]
        public async Task UpdateAsync_WithConcurrency_MissingVersion_Throws()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            helper.Setup(h => h.ExecuteNonQueryAsync(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);
            GenericRepository<NoVersionEntity> repo = new(helper.Object, "items");

            await Assert.ThrowsAsync<InvalidOperationException>(() => repo.UpdateAsync(new NoVersionEntity { Id = 9, Name = "new" }, useConcurrency: true));
        }

        /// <summary>Proves a nullable Version set to null fails instead of updating without a guard.</summary>
        [Fact]
        public async Task UpdateAsync_WithConcurrency_NullableVersion_Throws()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            helper.Setup(h => h.ExecuteNonQueryAsync(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);
            GenericRepository<NullableVersionEntity> repo = new(helper.Object, "items");

            await Assert.ThrowsAsync<ArgumentException>(() => repo.UpdateAsync(new NullableVersionEntity { Id = 9, Name = "new", Version = null }, useConcurrency: true));
        }

        [Fact]
        public async Task UpdateAsync_WithoutConcurrency_UpdatesAllColumnsExceptKey()
        {
            var (repo, capture) = CreateNonQueryCaptureRepo();
            int affected = await repo.UpdateAsync(new TestEntity { Id = 9, Name = "new", Version = 2 });

            Assert.Equal(1, affected);
            Assert.NotNull(capture.Value);
            Assert.Contains("UPDATE \"items\" SET", capture.Value);
            Assert.Contains("\"Name\" = @p0", capture.Value);
            Assert.Contains("\"Version\" = @p1", capture.Value);
            Assert.Contains("WHERE \"Id\" = @p2", capture.Value);
            Assert.DoesNotContain("version = @", capture.Value);
        }

        /// <summary>
        /// A mutable holder for SQL captured by a mocked helper callback.
        /// </summary>
        private static (GenericRepository<TestEntity> Repo, SqlCapture Capture) CreateAddCaptureRepo()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            SqlCapture capture = new SqlCapture();
            helper.Setup(h => h.ExecuteScalarAsync<object>(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, IEnumerable<PgParameter>, CancellationToken>((sql, parameters, ct) => capture.Value = sql)
                .ReturnsAsync((object)42);
            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            return (repo, capture);
        }

        private static Mock<IPostgreSqlHelper> CreateHelperMock()
        {
            Mock<IPostgreSqlHelper> mock = new Mock<IPostgreSqlHelper>(MockBehavior.Strict);
            mock.SetupGet(h => h.Schema).Returns((string?)null);
            mock.Setup(h => h.QuoteIdentifier(It.IsAny<string>())).Returns<string>(segment => "\"" + segment.Replace("\"", "\"\"") + "\"");
            return mock;
        }

        private static (GenericRepository<TestEntity> Repo, SqlCapture Capture) CreateNonQueryCaptureRepo()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            SqlCapture capture = new SqlCapture();
            helper.Setup(h => h.ExecuteNonQueryAsync(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, IEnumerable<PgParameter>, CancellationToken>((sql, parameters, ct) => capture.Value = sql)
                .ReturnsAsync(1);
            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            return (repo, capture);
        }

        private static (GenericRepository<TestEntity> Repo, SqlCapture Capture) CreateQueryCaptureRepo()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            SqlCapture capture = new SqlCapture();
            helper.Setup(h => h.QueryAsync<TestEntity>(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<Func<NpgsqlDataReader, int[], TestEntity>>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, IReadOnlyList<string>, Func<NpgsqlDataReader, int[], TestEntity>, IEnumerable<PgParameter>, CancellationToken>((sql, columns, map, parameters, ct) => capture.Value = sql)
                .Returns(ToAsyncEnumerable(new List<TestEntity>()));
            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            return (repo, capture);
        }

        private static async IAsyncEnumerable<T> ToAsyncEnumerable<T>(IEnumerable<T> items, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            foreach (T item in items)
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return item;
            }

            await Task.CompletedTask;
        }

        /// <summary>
        /// An entity with a get-only computed property that must never be selected.
        /// </summary>
        public class GetOnlyEntity
        {
            /// <summary>A get-only computed value.</summary>
            public int Computed => Id * 2;

            /// <summary>The primary key.</summary>
            public int Id { get; set; }

            /// <summary>A mutable text column.</summary>
            public string? Name { get; set; }
        }

        /// <summary>
        /// An entity without a key property.
        /// </summary>
        public class NoKeyEntity
        {
            /// <summary>A property without an Id.</summary>
            public string? Name { get; set; }
        }

        /// <summary>
        /// An entity without a Version property for concurrency tests.
        /// </summary>
        public class NoVersionEntity
        {
            /// <summary>The primary key.</summary>
            public int Id { get; set; }

            /// <summary>A mutable text column.</summary>
            public string? Name { get; set; }
        }

        /// <summary>
        /// An entity with a nullable Version property for concurrency tests.
        /// </summary>
        public class NullableVersionEntity
        {
            /// <summary>The primary key.</summary>
            public int Id { get; set; }

            /// <summary>A mutable text column.</summary>
            public string? Name { get; set; }

            /// <summary>The optimistic-concurrency version.</summary>
            public int? Version { get; set; }
        }

        /// <summary>
        /// A mutable holder for SQL captured by a mocked helper callback.
        /// </summary>
        private sealed class SqlCapture
        {
            /// <summary>The captured SQL, or null before the callback runs.</summary>
            public string? Value;
        }

        /// <summary>
        /// An entity with a Version property so concurrency paths can be exercised.
        /// </summary>
        public class TestEntity
        {
            /// <summary>The primary key.</summary>
            public int Id { get; set; }

            /// <summary>A mutable text column.</summary>
            public string? Name { get; set; }

            /// <summary>The optimistic-concurrency version.</summary>
            public int Version { get; set; }
        }
    }
}
