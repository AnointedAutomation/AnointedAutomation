// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Repository.SqlServer;
using Microsoft.Data.SqlClient;
using Xunit;

namespace AnointedAutomation.Repository.SqlServer.Tests
{
    /// <summary>
    /// Integration coverage for #2001: identity output, rowversion optimistic concurrency, composite and unique
    /// natural keys, insert-or-update/try-insert, reserved identifiers in a non-default schema, transactions with
    /// savepoints and isolation levels, bounded streaming and stable keyset/offset paging. Each test skips unless
    /// the SqlServerConnectionString environment variable names an accessible SQL Server database.
    /// </summary>
    public class SqlServerRepositoryIntegrationTests
    {
        private const string ClearTablesSql = @"
DELETE FROM dbo.SqlServerTestPaging;
DELETE FROM dbo.SqlServerTestUniqueTargets;
DELETE FROM sales.[Order];
DELETE FROM dbo.SqlServerTestComposites;
DELETE FROM dbo.SqlServerTestRowversions;
DELETE FROM dbo.SqlServerTestWidgets;";

        private const string CreateTablesSql = @"
IF OBJECT_ID(N'dbo.SqlServerTestWidgets', N'U') IS NOT NULL DROP TABLE dbo.SqlServerTestWidgets;
CREATE TABLE dbo.SqlServerTestWidgets (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Name nvarchar(100) NOT NULL,
    Amount decimal(18,4) NOT NULL,
    CreatedUtc datetime2(7) NOT NULL,
    [When] datetimeoffset(3) NOT NULL,
    Token uniqueidentifier NOT NULL,
    Payload varbinary(max) NOT NULL,
    Nickname nvarchar(100) NULL,
    Code varchar(20) NOT NULL
);
IF OBJECT_ID(N'dbo.SqlServerTestRowversions', N'U') IS NOT NULL DROP TABLE dbo.SqlServerTestRowversions;
CREATE TABLE dbo.SqlServerTestRowversions (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    RowVersion rowversion NOT NULL,
    Name nvarchar(100) NOT NULL
);
IF OBJECT_ID(N'dbo.SqlServerTestComposites', N'U') IS NOT NULL DROP TABLE dbo.SqlServerTestComposites;
CREATE TABLE dbo.SqlServerTestComposites (
    TenantId int NOT NULL,
    Number int NOT NULL,
    Email nvarchar(200) NOT NULL,
    Value nvarchar(200) NOT NULL,
    PRIMARY KEY (TenantId, Number)
);
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = N'sales') EXEC(N'CREATE SCHEMA sales');
IF OBJECT_ID(N'sales.[Order]', N'U') IS NOT NULL DROP TABLE sales.[Order];
CREATE TABLE sales.[Order] (
    Id int NOT NULL PRIMARY KEY,
    [Order] nvarchar(100) NOT NULL,
    [Select] nvarchar(100) NULL
);
IF OBJECT_ID(N'dbo.SqlServerTestUniqueTargets', N'U') IS NOT NULL DROP TABLE dbo.SqlServerTestUniqueTargets;
CREATE TABLE dbo.SqlServerTestUniqueTargets (
    Email nvarchar(200) NOT NULL PRIMARY KEY,
    Id int NOT NULL,
    Value nvarchar(200) NOT NULL
);
IF OBJECT_ID(N'dbo.SqlServerTestPaging', N'U') IS NOT NULL DROP TABLE dbo.SqlServerTestPaging;
CREATE TABLE dbo.SqlServerTestPaging (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Value nvarchar(100) NOT NULL
);";

        private static readonly SemaphoreSlim SchemaGate = new SemaphoreSlim(1, 1);
        private static bool _schemaReady;

        /// <summary>Proves two race-safe inserts on the same unique target let exactly one win and leave one row.</summary>
        [SkippableFact]
        public async Task Concurrency_TryInsert_ExactlyOneWins()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);
            string connectionString = RequireConnectionString();

            using SqlServerHelper first = new SqlServerHelper(connectionString);
            using SqlServerHelper second = new SqlServerHelper(connectionString);
            UniqueTargetEntity left = new UniqueTargetEntity { Email = "race@example.test", Id = 1, Value = "left" };
            UniqueTargetEntity right = new UniqueTargetEntity { Email = "race@example.test", Id = 2, Value = "right" };

            bool[] results = await Task.WhenAll(first.TryInsertAsync(left), second.TryInsertAsync(right));

            Assert.Equal(1, results.Count(result => result));
            Assert.Equal(1, await helper.CountAsync<UniqueTargetEntity>());
            Assert.Equal(1, await helper.CountAsync<UniqueTargetEntity>("Value = @p0", "left"));
        }

        /// <summary>Proves a composite primary key can be deleted as a whole and that the row is then gone.</summary>
        [SkippableFact]
        public async Task Delete_CompositeKey_DeletesRow()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);
            CompositeEntity entity = new CompositeEntity { TenantId = 10, Number = 20, Email = "composite@example.test", Value = "value" };

            await helper.InsertAsync(entity);
            Assert.True(await helper.DeleteAsync(entity));
            Assert.Null(await helper.GetAsync<CompositeEntity>(new Dictionary<string, object?> { ["TenantId"] = 10, ["Number"] = 20 }));
            Assert.Equal(0, await helper.CountAsync<CompositeEntity>());
        }

        /// <summary>Proves a single-key row can be deleted by key value and that a second delete reports no row.</summary>
        [SkippableFact]
        public async Task Delete_SingleKey_DeletesRow()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);
            Widget entity = await helper.InsertAsync(NewWidget("delete-me"));

            Assert.True(await helper.DeleteAsync<Widget>(entity.Id));
            Assert.False(await helper.DeleteAsync<Widget>(entity.Id));
            Assert.Null(await helper.GetByIdAsync<Widget>(entity.Id));
        }

        /// <summary>Proves catalog lookups report the mapped columns and both schemas' tables.</summary>
        [SkippableFact]
        public async Task GetColumnNames_And_TableNames_ReportMappedObjects()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);

            IReadOnlyList<string> columns = await helper.GetColumnNamesAsync("SqlServerTestWidgets");
            IReadOnlyList<string> tables = await helper.GetTableNamesAsync();

            Assert.Contains("Nickname", columns, StringComparer.Ordinal);
            Assert.Contains("Payload", columns, StringComparer.Ordinal);
            Assert.Contains("SqlServerTestWidgets", tables, StringComparer.Ordinal);
            Assert.Contains("Order", tables, StringComparer.Ordinal);
        }

        /// <summary>
        /// Proves insert-or-update updates the existing row when the unique key is violated and try-insert reports
        /// false instead of throwing for the same duplicate.
        /// </summary>
        [SkippableFact]
        public async Task InsertOrUpdate_TryInsert_Duplicate_ReturnsFalse()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);
            UniqueTargetEntity original = new UniqueTargetEntity { Email = "upsert@example.test", Id = 1, Value = "v1" };
            await helper.InsertAsync(original);

            Assert.False(await helper.TryInsertAsync(new UniqueTargetEntity { Email = "upsert@example.test", Id = 2, Value = "ignored" }));

            UniqueTargetEntity updated = await helper.InsertOrUpdateAsync(new UniqueTargetEntity { Email = "upsert@example.test", Id = 3, Value = "v2" });

            Assert.Equal("upsert@example.test", updated.Email);
            Assert.Equal(3, updated.Id);
            Assert.Equal("v2", updated.Value);
            Assert.Equal(1, await helper.CountAsync<UniqueTargetEntity>());
        }

        /// <summary>
        /// Proves an insert with an identity column populates the generated key and round-trips decimal, datetime2,
        /// datetimeoffset, GUID, varbinary, NULL and empty-string values without coercion or truncation.
        /// </summary>
        [SkippableFact]
        public async Task Insert_InsertsWidgetAndPopulatesIdentity()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);
            Widget entity = NewWidget("round-trip");

            await helper.InsertAsync(entity);

            Assert.True(entity.Id > 0);
            Assert.NotNull(entity.Payload);

            Widget? loaded = await helper.GetByIdAsync<Widget>(entity.Id);
            Assert.NotNull(loaded);
            Assert.Equal(entity.Id, loaded.Id);
            Assert.Equal(entity.Name, loaded.Name);
            Assert.Equal(entity.Amount, loaded.Amount);
            Assert.Equal(entity.CreatedUtc, loaded.CreatedUtc);
            Assert.Equal(entity.When, loaded.When);
            Assert.Equal(entity.Token, loaded.Token);
            Assert.Equal(entity.Payload, loaded.Payload);
            Assert.Null(loaded.Nickname);
            Assert.Equal(string.Empty, loaded.Code);
        }

        /// <summary>Proves a rollback discards an insert made inside the transaction.</summary>
        [SkippableFact]
        public async Task Insert_Rollback_DiscardsInsert()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);
            await helper.BeginTransactionAsync();
            await helper.InsertAsync(NewWidget("rolled-back"));

            await helper.RollbackAsync();

            Assert.Equal(0, await helper.CountAsync<Widget>("Name = @p0", "rolled-back"));
        }

        /// <summary>
        /// Proves keyset paging returns ordered, duplicate-free pages and sees a row inserted after the first page.
        /// </summary>
        [SkippableFact]
        public async Task KeysetPaging_IsStableWhenRowsAreInserted()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);
            for (int index = 0; index < 5; index++)
            {
                await helper.InsertAsync(new PagingEntity { Value = "page-" + index });
            }

            IGenericSqlServerRepository<PagingEntity> repository = new SqlServerRepository<PagingEntity>(helper);
            IReadOnlyList<PagingEntity> first = await repository.GetPageAfterAsync(null, "Id", false, 0, 2);
            IReadOnlyList<PagingEntity> second = await repository.GetPageAfterAsync(null, "Id", false, first[first.Count - 1].Id, 2);
            IReadOnlyList<PagingEntity> third = await repository.GetPageAfterAsync(null, "Id", false, second[second.Count - 1].Id, 2);

            List<int> ids = first.Select(entity => entity.Id).Concat(second.Select(entity => entity.Id)).Concat(third.Select(entity => entity.Id)).ToList();
            Assert.Equal(5, ids.Count);
            Assert.Equal(5, ids.Distinct().Count());
            Assert.Equal(ids.OrderBy(id => id).ToArray(), ids.ToArray());

            int newId = (await helper.InsertAsync(new PagingEntity { Value = "inserted-later" })).Id;
            IReadOnlyList<PagingEntity> next = await repository.GetPageAfterAsync(null, "Id", false, third[third.Count - 1].Id, 2);

            Assert.Contains(next, entity => entity.Id == newId);
            Assert.All(next, entity => Assert.True(entity.Id > third[third.Count - 1].Id));
        }

        /// <summary>Proves offset paging returns stable, duplicate-free pages in ascending and descending order.</summary>
        [SkippableFact]
        public async Task OffsetPaging_ReturnsRequestedPages()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);
            for (int index = 0; index < 5; index++)
            {
                await helper.InsertAsync(new PagingEntity { Value = "offset-" + index });
            }

            IGenericSqlServerRepository<PagingEntity> repository = new SqlServerRepository<PagingEntity>(helper);
            IReadOnlyList<PagingEntity> first = await repository.GetPagedAsync(null, "Id", false, 0, 2);
            IReadOnlyList<PagingEntity> second = await repository.GetPagedAsync(null, "Id", false, 2, 2);
            IReadOnlyList<PagingEntity> third = await repository.GetPagedAsync(null, "Id", false, 4, 2);
            IReadOnlyList<PagingEntity> descending = await repository.GetPagedAsync(null, "Id", true, 0, 2);

            List<int> ascending = first.Select(entity => entity.Id)
                .Concat(second.Select(entity => entity.Id))
                .Concat(third.Select(entity => entity.Id))
                .ToList();
            Assert.Equal(5, ascending.Count);
            Assert.Equal(5, ascending.Distinct().Count());
            Assert.Equal(ascending.OrderBy(id => id).ToArray(), ascending.ToArray());
            Assert.Equal(ascending.Take(2).Reverse().Select(id => id).ToArray(), descending.Select(entity => entity.Id).ToArray());
        }

        /// <summary>Proves reserved table and column names work in a non-default schema through quoted identifiers.</summary>
        [SkippableFact]
        public async Task ReservedNames_WorkInSalesSchema()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);
            ReservedEntity entity = new ReservedEntity { Id = 77, Order = "SELECT * FROM [Order]", Selection = "kept" };

            await helper.InsertAsync(entity);
            ReservedEntity? loaded = await helper.GetByIdAsync<ReservedEntity>(entity.Id);
            Assert.NotNull(loaded);
            Assert.Equal(entity.Order, loaded.Order);
            Assert.Equal(entity.Selection, loaded.Selection);

            IReadOnlyList<string> columns = await helper.GetColumnNamesAsync("Order", "sales");
            Assert.Contains("Order", columns, StringComparer.Ordinal);
            Assert.Contains("Select", columns, StringComparer.Ordinal);

            Assert.True(await helper.DeleteAsync<ReservedEntity>(entity.Id));
        }

        /// <summary>Proves an UPDATE with a stale rowversion affects zero rows while a fresh token updates once.</summary>
        [SkippableFact]
        public async Task Rowversion_StaleUpdate_FailsAndFreshUpdate_Succeeds()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);
            RowversionEntity original = await helper.InsertAsync(new RowversionEntity { Name = "original" });
            Assert.NotNull(original.RowVersion);

            RowversionEntity? fresh = await helper.GetByIdAsync<RowversionEntity>(original.Id);
            Assert.NotNull(fresh);
            fresh.Name = "updated";
            Assert.True(await helper.UpdateAsync(fresh));

            original.Name = "stale";
            Assert.False(await helper.UpdateAsync(original));

            RowversionEntity? loaded = await helper.GetByIdAsync<RowversionEntity>(original.Id);
            Assert.NotNull(loaded);
            Assert.Equal("updated", loaded.Name);
        }

        /// <summary>Proves rolling back to a savepoint keeps work committed before it and discards work after it.</summary>
        [SkippableFact]
        public async Task Savepoint_RollbackToSavepoint_KeepsEarlierInsert()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);
            await helper.BeginTransactionAsync();
            Widget before = await helper.InsertAsync(NewWidget("before-savepoint"));
            await helper.SaveTransactionAsync("sp1");
            Widget after = await helper.InsertAsync(NewWidget("after-savepoint"));

            await helper.RollbackToSavepointAsync("sp1");

            Assert.True(await helper.AnyAsync<Widget>("Name = @p0", before.Name));
            Assert.False(await helper.AnyAsync<Widget>("Name = @p0", after.Name));
            await helper.CommitAsync();
            Assert.True(await helper.AnyAsync<Widget>("Name = @p0", before.Name));
            Assert.False(await helper.AnyAsync<Widget>("Name = @p0", after.Name));
        }

        /// <summary>Proves streaming is bounded by maxRows and an early exit disposes the reader without error.</summary>
        [SkippableFact]
        public async Task Streaming_StopsAtMaxRows()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);
            for (int index = 0; index < 5; index++)
            {
                await helper.InsertAsync(new PagingEntity { Value = "stream-" + index });
            }

            List<int> bounded = new List<int>();
            await foreach (int id in helper.StreamAsync<int>(
                "SELECT Id FROM dbo.SqlServerTestPaging ORDER BY Id",
                reader => reader.GetInt32(0),
                maxRows: 2,
                timeoutSeconds: 30))
            {
                bounded.Add(id);
            }

            Assert.Equal(2, bounded.Count);

            List<int> earlyExit = new List<int>();
            await using IAsyncEnumerator<int> enumerator = helper
                .StreamAsync<int>(
                    "SELECT Id FROM dbo.SqlServerTestPaging ORDER BY Id",
                    reader => reader.GetInt32(0),
                    maxRows: 100,
                    timeoutSeconds: 30)
                .GetAsyncEnumerator();
            Assert.True(await enumerator.MoveNextAsync());
            earlyExit.Add(enumerator.Current);
            await enumerator.DisposeAsync();

            Assert.Single(earlyExit);
        }

        /// <summary>Proves TestConnectionAsync opens the configured database and returns true.</summary>
        [SkippableFact]
        public async Task TestConnectionAsync_ReturnsTrue()
        {
            using SqlServerHelper helper = new SqlServerHelper(RequireConnectionString());

            Assert.True(await helper.TestConnectionAsync());
        }

        /// <summary>Proves a committed transaction persists inserts and parameterized non-queries.</summary>
        [SkippableFact]
        public async Task Transaction_Commit_PersistsInsert()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);
            await helper.BeginTransactionAsync();
            await helper.InsertAsync(NewWidget("committed"));
            int affected = await helper.ExecuteAsync("UPDATE dbo.SqlServerTestWidgets SET Code = @p0 WHERE Name = @p1", "updated", "committed");
            Assert.Equal(1, affected);

            await helper.CommitAsync();

            Assert.True(await helper.AnyAsync<Widget>("Name = @p0 AND Code = @p1", "committed", "updated"));
        }

        /// <summary>Proves the requested Serializable isolation level is the one active on the connection.</summary>
        [SkippableFact]
        public async Task Transaction_IsolationSerializable_IsUsed()
        {
            SqlServerHelper helper = await CreateHelperAsync();
            await ClearTablesAsync(helper);
            await helper.BeginTransactionAsync(IsolationLevel.Serializable);

            List<int> levels = await helper.QueryAsync<int>(
                "SELECT transaction_isolation_level FROM sys.dm_exec_sessions WHERE session_id = @@SPID",
                reader => reader.GetInt32(0));

            Assert.Single(levels);
            Assert.Equal(4, levels[0]);
            await helper.CommitAsync();
        }

        private static async Task ClearTablesAsync(SqlServerHelper helper)
        {
            await helper.ExecuteAsync(ClearTablesSql);
        }

        private static async Task<SqlServerHelper> CreateHelperAsync()
        {
            SqlServerHelper helper = new SqlServerHelper(RequireConnectionString());
            await EnsureSchemaAsync(helper);
            return helper;
        }

        private static async Task EnsureSchemaAsync(SqlServerHelper helper)
        {
            await SchemaGate.WaitAsync();
            try
            {
                if (_schemaReady)
                {
                    return;
                }

                await helper.ExecuteAsync(CreateTablesSql);
                _schemaReady = true;
            }
            finally
            {
                SchemaGate.Release();
            }
        }

        private static Widget NewWidget(string name)
        {
            return new Widget
            {
                Amount = 12345.6789m,
                Code = "CODE",
                CreatedUtc = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                Name = name,
                Nickname = null,
                Payload = new byte[] { 0x00, 0x01, 0xFF },
                Token = new Guid("11111111-2222-3333-4444-555555555555"),
                When = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(-5)),
            };
        }

        private static string RequireConnectionString()
        {
            string? connectionString = Environment.GetEnvironmentVariable("SqlServerConnectionString");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                Skip.If(true, "Set SqlServerConnectionString to a SQL Server database to run the integration tests.");
                return string.Empty;
            }

            return connectionString;
        }
    }
}