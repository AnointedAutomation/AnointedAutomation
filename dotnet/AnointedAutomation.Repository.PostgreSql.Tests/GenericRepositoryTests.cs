// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Repository.PostgreSql;
using Moq;
using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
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
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            string? capturedSql = null;
            helper.Setup(h => h.ExecuteScalarAsync<object>(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, IEnumerable<PgParameter>, CancellationToken>((sql, parameters, ct) => capturedSql = sql)
                .ReturnsAsync((object)42);

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            TestEntity entity = new TestEntity { Name = "alpha" };
            TestEntity result = await repo.AddAsync(entity);

            Assert.Same(entity, result);
            Assert.Equal(42, entity.Id);
            Assert.NotNull(capturedSql);
            Assert.Contains("INSERT INTO", capturedSql);
            Assert.Contains("RETURNING", capturedSql);
        }

        [Fact]
        public async Task AddRangeAsync_ReturnsCount()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            helper.Setup(h => h.ExecuteScalarAsync<object>(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((object)1);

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
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            string? capturedSql = null;
            helper.Setup(h => h.ExecuteNonQueryAsync(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, IEnumerable<PgParameter>, CancellationToken>((sql, parameters, ct) => capturedSql = sql)
                .ReturnsAsync(1);

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            int affected = await repo.DeleteAsync(9, version: 3, useConcurrency: true);

            Assert.Equal(1, affected);
            Assert.NotNull(capturedSql);
            Assert.Equal("DELETE FROM \"items\" WHERE \"Id\" = @p0 AND version = @p1", capturedSql);
        }

        [Fact]
        public async Task DeleteAsync_WithoutConcurrency_DeletesByKey()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            string? capturedSql = null;
            helper.Setup(h => h.ExecuteNonQueryAsync(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, IEnumerable<PgParameter>, CancellationToken>((sql, parameters, ct) => capturedSql = sql)
                .ReturnsAsync(1);

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            int affected = await repo.DeleteAsync(9);

            Assert.Equal(1, affected);
            Assert.NotNull(capturedSql);
            Assert.Equal("DELETE FROM \"items\" WHERE \"Id\" = @p0", capturedSql);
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

        [Fact]
        public async Task GetByIdAsync_ReturnsMappedEntity()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            string? capturedSql = null;
            TestEntity expected = new TestEntity { Id = 9, Name = "found" };
            helper.Setup(h => h.QueryFirstOrDefaultAsync<TestEntity>(It.IsAny<string>(), It.IsAny<Func<NpgsqlDataReader, TestEntity>>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, Func<NpgsqlDataReader, TestEntity>, IEnumerable<PgParameter>, CancellationToken>((sql, map, parameters, ct) => capturedSql = sql)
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
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            string? capturedSql = null;
            helper.Setup(h => h.QueryAsync<TestEntity>(It.IsAny<string>(), It.IsAny<Func<NpgsqlDataReader, TestEntity>>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, Func<NpgsqlDataReader, TestEntity>, IEnumerable<PgParameter>, CancellationToken>((sql, map, parameters, ct) => capturedSql = sql)
                .Returns(ToAsyncEnumerable(new List<TestEntity>()));

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            List<TestEntity> page = await repo.GetPagedAsync(5);

            Assert.Empty(page);
            Assert.NotNull(capturedSql);
            Assert.Equal("SELECT \"Id\" AS \"Id\", \"Name\" AS \"Name\", \"Version\" AS \"Version\" FROM \"items\" ORDER BY \"Id\" ASC LIMIT @p0", capturedSql);
        }

        [Fact]
        public async Task GetPagedAsync_AscendingWithAfter_AddsGreaterThan()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            string? capturedSql = null;
            helper.Setup(h => h.QueryAsync<TestEntity>(It.IsAny<string>(), It.IsAny<Func<NpgsqlDataReader, TestEntity>>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, Func<NpgsqlDataReader, TestEntity>, IEnumerable<PgParameter>, CancellationToken>((sql, map, parameters, ct) => capturedSql = sql)
                .Returns(ToAsyncEnumerable(new List<TestEntity>()));

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            await repo.GetPagedAsync(5, after: 10);

            Assert.NotNull(capturedSql);
            Assert.Contains("WHERE \"Id\" > @p0", capturedSql);
            Assert.Contains("ORDER BY \"Id\" ASC LIMIT @p1", capturedSql);
        }

        [Fact]
        public async Task GetPagedAsync_Descending_UsesLessThanAndDesc()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            string? capturedSql = null;
            helper.Setup(h => h.QueryAsync<TestEntity>(It.IsAny<string>(), It.IsAny<Func<NpgsqlDataReader, TestEntity>>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, Func<NpgsqlDataReader, TestEntity>, IEnumerable<PgParameter>, CancellationToken>((sql, map, parameters, ct) => capturedSql = sql)
                .Returns(ToAsyncEnumerable(new List<TestEntity>()));

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            await repo.GetPagedAsync(5, after: 10, descending: true);

            Assert.NotNull(capturedSql);
            Assert.Contains("WHERE \"Id\" < @p0", capturedSql);
            Assert.Contains("ORDER BY \"Id\" DESC LIMIT @p1", capturedSql);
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

        [Fact]
        public async Task UpdateAsync_WithConcurrency_MatchesVersion()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            string? capturedSql = null;
            helper.Setup(h => h.ExecuteNonQueryAsync(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, IEnumerable<PgParameter>, CancellationToken>((sql, parameters, ct) => capturedSql = sql)
                .ReturnsAsync(1);

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            int affected = await repo.UpdateAsync(new TestEntity { Id = 9, Name = "new", Version = 2 }, useConcurrency: true);

            Assert.Equal(1, affected);
            Assert.NotNull(capturedSql);
            Assert.Contains("AND version = @p3", capturedSql);
        }

        [Fact]
        public async Task UpdateAsync_WithoutConcurrency_UpdatesAllColumnsExceptKey()
        {
            Mock<IPostgreSqlHelper> helper = CreateHelperMock();
            string? capturedSql = null;
            helper.Setup(h => h.ExecuteNonQueryAsync(It.IsAny<string>(), It.IsAny<IEnumerable<PgParameter>>(), It.IsAny<CancellationToken>()))
                .Callback<string, IEnumerable<PgParameter>, CancellationToken>((sql, parameters, ct) => capturedSql = sql)
                .ReturnsAsync(1);

            GenericRepository<TestEntity> repo = new GenericRepository<TestEntity>(helper.Object, "items");
            int affected = await repo.UpdateAsync(new TestEntity { Id = 9, Name = "new", Version = 2 });

            Assert.Equal(1, affected);
            Assert.NotNull(capturedSql);
            Assert.Contains("UPDATE \"items\" SET", capturedSql);
            Assert.Contains("\"Name\" = @p0", capturedSql);
            Assert.Contains("\"Version\" = @p1", capturedSql);
            Assert.Contains("WHERE \"Id\" = @p2", capturedSql);
            Assert.DoesNotContain("version = @", capturedSql);
        }

        private static Mock<IPostgreSqlHelper> CreateHelperMock()
        {
            Mock<IPostgreSqlHelper> mock = new Mock<IPostgreSqlHelper>(MockBehavior.Strict);
            mock.SetupGet(h => h.Schema).Returns((string?)null);
            mock.Setup(h => h.QuoteIdentifier(It.IsAny<string>())).Returns<string>(segment => "\"" + segment.Replace("\"", "\"\"") + "\"");
            return mock;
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
        /// An entity without a key property.
        /// </summary>
        public class NoKeyEntity
        {
            /// <summary>A property without an Id.</summary>
            public string? Name { get; set; }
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
