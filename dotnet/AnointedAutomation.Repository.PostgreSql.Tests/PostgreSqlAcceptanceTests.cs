// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using AnointedAutomation.Repository.PostgreSql;
using Npgsql;
using NpgsqlTypes;
using Xunit;

namespace AnointedAutomation.Repository.PostgreSql.Tests
{
    /// <summary>
    /// Acceptance tests that run against a live PostgreSQL instance when one is configured.
    /// The tests skip themselves when <c>POSTGRES_CONNECTION_STRING</c> is not reachable.
    /// </summary>
    public class PostgreSqlAcceptanceTests
    {
        [SkippableFact]
        public async Task AddRangeAsync_RollsBackWholeRangeOnFailure()
        {
            await PostgreSqlFixture.SkipIfUnavailableAsync();
            await using PostgreSqlHelper helper = await PostgreSqlFixture.CreateHelperAsync();
            await PostgreSqlFixture.ExecuteAsync(helper, "DROP TABLE IF EXISTS \"RangeItems\"");
            await PostgreSqlFixture.ExecuteAsync(helper, """
                CREATE TABLE "RangeItems" (
                    "Id" integer PRIMARY KEY,
                    "Name" text NOT NULL,
                    "Version" integer NOT NULL
                )
                """);

            GenericRepository<IntegrationItem> repo = new(helper, "RangeItems");
            await repo.AddAsync(new IntegrationItem { Id = 1, Name = "existing", Version = 0 });
            await Assert.ThrowsAnyAsync<NpgsqlException>(() => repo.AddRangeAsync(new[]
            {
                new IntegrationItem { Id = 2, Name = "new", Version = 0 },
                new IntegrationItem { Id = 1, Name = "duplicate", Version = 0 }
            }));

            Assert.Equal(1, await repo.CountAsync());
            Assert.Null(await repo.GetByIdAsync(2));
        }

        [SkippableFact]
        public async Task ConcurrentVersionUpdates_ExactlyOneWins()
        {
            await PostgreSqlFixture.SkipIfUnavailableAsync();
            await using PostgreSqlHelper helper = await PostgreSqlFixture.CreateHelperAsync();
            await PostgreSqlFixture.ExecuteAsync(helper, "DROP TABLE IF EXISTS \"ConcurrentItems\"");
            await PostgreSqlFixture.ExecuteAsync(helper, """
                CREATE TABLE "ConcurrentItems" (
                    "Id" integer PRIMARY KEY,
                    "Name" text NOT NULL,
                    "Version" integer NOT NULL
                )
                """);

            GenericRepository<IntegrationItem> repo = new(helper, "ConcurrentItems");
            await repo.AddAsync(new IntegrationItem { Id = 1, Name = "base", Version = 1 });

            TaskCompletionSource<bool> ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
            Task<int> first = Task.Run(async () =>
            {
                await ready.Task;
                return await repo.UpdateAsync(new IntegrationItem { Id = 1, Name = "winner", Version = 1 }, useConcurrency: true);
            });
            Task<int> second = Task.Run(async () =>
            {
                await ready.Task;
                return await repo.UpdateAsync(new IntegrationItem { Id = 1, Name = "loser", Version = 1 }, useConcurrency: true);
            });
            ready.SetResult(true);
            int[] results = await Task.WhenAll(first, second);

            Assert.Single(results, result => result == 1);
            Assert.Single(results, result => result == 0);
            IntegrationItem? reloaded = await repo.GetByIdAsync(1);
            Assert.NotNull(reloaded);
            Assert.Equal(2, reloaded.Version);
        }

        [SkippableFact]
        public async Task CountAsync_WithNamedParameter_HonorsCallerName()
        {
            await PostgreSqlFixture.SkipIfUnavailableAsync();
            await using PostgreSqlHelper helper = await PostgreSqlFixture.CreateHelperAsync();
            await PostgreSqlFixture.ExecuteAsync(helper, "DROP TABLE IF EXISTS \"NamedItems\"");
            await PostgreSqlFixture.ExecuteAsync(helper, """
                CREATE TABLE "NamedItems" (
                    "Id" integer PRIMARY KEY,
                    "Email" text,
                    "Name" text NOT NULL,
                    "Version" integer NOT NULL
                )
                """);

            GenericRepository<IntegrationItem> repo = new(helper, "NamedItems");
            await repo.AddAsync(new IntegrationItem { Id = 1, Name = "match", Version = 0 });
            await repo.AddAsync(new IntegrationItem { Id = 2, Name = "other", Version = 0 });
            await helper.ExecuteNonQueryAsync(
                "UPDATE \"NamedItems\" SET \"Email\" = 'match@example.com' WHERE \"Id\" = 1",
                Array.Empty<PgParameter>());
            await helper.ExecuteNonQueryAsync(
                "UPDATE \"NamedItems\" SET \"Email\" = 'other@example.com' WHERE \"Id\" = 2",
                Array.Empty<PgParameter>());

            long count = await repo.CountAsync(
                "\"Email\" = @email",
                new[] { new PgParameter("email", NpgsqlDbType.Text, "match@example.com") });

            Assert.Equal(1, count);
        }

        [SkippableFact]
        public async Task DisposeTransaction_RollsBackUncommittedRow()
        {
            await PostgreSqlFixture.SkipIfUnavailableAsync();
            await using PostgreSqlHelper helper = await PostgreSqlFixture.CreateHelperAsync();
            await PostgreSqlFixture.ExecuteAsync(helper, "DROP TABLE IF EXISTS \"DisposeItems\"");
            await PostgreSqlFixture.ExecuteAsync(helper, """
                CREATE TABLE "DisposeItems" (
                    "Id" integer PRIMARY KEY,
                    "Name" text NOT NULL,
                    "Version" integer NOT NULL
                )
                """);

            GenericRepository<IntegrationItem> repo = new(helper, "DisposeItems");
            await using IPostgreSqlTransaction transaction = await helper.BeginTransactionAsync();
            await transaction.ExecuteNonQueryAsync(
                "INSERT INTO \"DisposeItems\" (\"Id\", \"Name\", \"Version\") VALUES (1, 'rolled back', 0)",
                Array.Empty<PgParameter>());
            await transaction.DisposeAsync();

            Assert.Equal(0, await repo.CountAsync());
            Assert.Null(await repo.GetByIdAsync(1));
        }

        [SkippableFact]
        public async Task FailedCommit_DisposesConnection_AndDoesNotLeakPoolSessions()
        {
            await PostgreSqlFixture.SkipIfUnavailableAsync();
            string? connectionString = PostgreSqlFixture.ConnectionString;
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("The PostgreSQL connection string is not configured.");
            }

            NpgsqlConnectionStringBuilder builder = new(connectionString);
            builder["Maximum Pool Size"] = 3;
            await using PostgreSqlHelper helper = new PostgreSqlHelper(builder.ConnectionString);
            await PostgreSqlFixture.ExecuteAsync(helper, "DROP TABLE IF EXISTS \"DeferredItems\"");
            await PostgreSqlFixture.ExecuteAsync(helper, """
                CREATE TABLE "DeferredItems" (
                    "Id" integer PRIMARY KEY,
                    "Value" text NOT NULL,
                    CONSTRAINT "UX_DeferredItems_Value" UNIQUE ("Value") DEFERRABLE INITIALLY DEFERRED
                )
                """);
            await helper.ExecuteNonQueryAsync(
                "INSERT INTO \"DeferredItems\" (\"Id\", \"Value\") VALUES (0, 'same')",
                Array.Empty<PgParameter>());

            for (int i = 0; i < 4; i++)
            {
                IPostgreSqlTransaction transaction = await helper.BeginTransactionAsync();
                await transaction.ExecuteNonQueryAsync(
                    "INSERT INTO \"DeferredItems\" (\"Id\", \"Value\") VALUES (1, 'same')",
                    Array.Empty<PgParameter>());
                await Assert.ThrowsAnyAsync<NpgsqlException>(() => transaction.CommitAsync());
                await transaction.DisposeAsync();
            }

            await helper.ExecuteNonQueryAsync(
                "INSERT INTO \"DeferredItems\" (\"Id\", \"Value\") VALUES (2, 'ok')",
                Array.Empty<PgParameter>());
            object? count = await helper.ExecuteScalarAsync<object>("SELECT count(*) FROM \"DeferredItems\"", Array.Empty<PgParameter>());
            Assert.Equal(2, Convert.ToInt64(count, CultureInfo.InvariantCulture));
        }

        [SkippableFact]
        public async Task GetPagedAsync_KeysetPagesAreCompleteAndStable()
        {
            await PostgreSqlFixture.SkipIfUnavailableAsync();
            await using PostgreSqlHelper helper = await PostgreSqlFixture.CreateHelperAsync();
            await PostgreSqlFixture.ExecuteAsync(helper, "DROP TABLE IF EXISTS \"PagedItems\"");
            await PostgreSqlFixture.ExecuteAsync(helper, """
                CREATE TABLE "PagedItems" (
                    "Id" integer PRIMARY KEY,
                    "Name" text NOT NULL,
                    "Version" integer NOT NULL
                )
                """);
            await PostgreSqlFixture.ExecuteAsync(helper, """
                INSERT INTO "PagedItems" ("Id", "Name", "Version")
                SELECT g, 'item' || g, 0 FROM generate_series(1, 23) AS g
                """);

            GenericRepository<IntegrationItem> repo = new(helper, "PagedItems");
            List<int> ascending = await PageIdsAsync(repo, descending: false);
            Assert.Equal(Enumerable.Range(1, 23), ascending);

            List<int> descending = await PageIdsAsync(repo, descending: true);
            Assert.Equal(Enumerable.Range(1, 23).Reverse(), descending);
        }

        [SkippableFact]
        public async Task Query_Cancellation_StreamsAndReleasesConnection()
        {
            await PostgreSqlFixture.SkipIfUnavailableAsync();
            await using PostgreSqlHelper helper = await PostgreSqlFixture.CreateHelperAsync();
            await PostgreSqlFixture.ExecuteAsync(helper, "DROP TABLE IF EXISTS \"ManyItems\"");
            await PostgreSqlFixture.ExecuteAsync(helper, """
                CREATE TABLE "ManyItems" (
                    "Id" integer PRIMARY KEY,
                    "Name" text NOT NULL,
                    "Version" integer NOT NULL
                )
                """);
            await PostgreSqlFixture.ExecuteAsync(helper, """
                INSERT INTO "ManyItems" ("Id", "Name", "Version")
                SELECT g, 'item' || g, 0 FROM generate_series(1, 1000) AS g
                """);

            using CancellationTokenSource cancellation = new();
            IAsyncEnumerable<IntegrationItem> stream = helper.QueryAsync<IntegrationItem>(
                "SELECT \"Id\", \"Name\", \"Version\" FROM \"ManyItems\" ORDER BY \"Id\"",
                reader => new IntegrationItem
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Version = reader.GetInt32(2)
                },
                Array.Empty<PgParameter>(),
                cancellation.Token);

            await using IAsyncEnumerator<IntegrationItem> enumerator = stream.GetAsyncEnumerator(cancellation.Token);
            Assert.True(await enumerator.MoveNextAsync());
            await cancellation.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            {
                await enumerator.MoveNextAsync();
            });

            object? count = await helper.ExecuteScalarAsync<object>("SELECT count(*) FROM \"ManyItems\"", Array.Empty<PgParameter>());
            Assert.Equal(1000, Convert.ToInt64(count, CultureInfo.InvariantCulture));
        }

        [SkippableFact]
        public async Task SchemaRoutingAndReservedIdentifiers_Work()
        {
            await PostgreSqlFixture.SkipIfUnavailableAsync();
            await using PostgreSqlHelper helper = await PostgreSqlFixture.CreateHelperAsync();
            await PostgreSqlFixture.ExecuteAsync(helper, "CREATE SCHEMA IF NOT EXISTS \"tenant_a\"");
            await PostgreSqlFixture.ExecuteAsync(helper, "DROP TABLE IF EXISTS \"tenant_a\".\"ReservedItems\"");
            await PostgreSqlFixture.ExecuteAsync(helper, """
                CREATE TABLE "tenant_a"."ReservedItems" (
                    "Id" integer PRIMARY KEY,
                    "Order" text NOT NULL,
                    "User" text NOT NULL,
                    "Select" text NOT NULL,
                    "Group" text NOT NULL,
                    "Name" text NOT NULL,
                    "MixedCase" text NOT NULL
                )
                """);

            GenericRepository<ReservedItem> repo = new(helper, "ReservedItems", "tenant_a");
            ReservedItem entity = new()
            {
                Id = 7,
                Order = "first",
                User = "u1",
                Select = "s1",
                Group = "g1",
                Name = "n1",
                MixedCase = "mc"
            };

            await repo.AddAsync(entity);
            ReservedItem? loaded = await repo.GetByIdAsync(7);
            Assert.NotNull(loaded);
            Assert.Equal(entity.Order, loaded.Order);
            Assert.Equal(entity.User, loaded.User);
            Assert.Equal(entity.Select, loaded.Select);
            Assert.Equal(entity.Group, loaded.Group);
            Assert.Equal(entity.Name, loaded.Name);
            Assert.Equal(entity.MixedCase, loaded.MixedCase);

            object? publicCount = await helper.ExecuteScalarAsync<object>(
                "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'ReservedItems'",
                Array.Empty<PgParameter>());
            Assert.Equal(0, Convert.ToInt64(publicCount, CultureInfo.InvariantCulture));
        }

        [SkippableFact]
        public async Task Types_RoundTrip_AllSupportedTypes()
        {
            await PostgreSqlFixture.SkipIfUnavailableAsync();
            await using PostgreSqlHelper helper = await PostgreSqlFixture.CreateHelperAsync();
            await PostgreSqlFixture.ExecuteAsync(helper, "DROP TABLE IF EXISTS \"TypedItems\"");
            await PostgreSqlFixture.ExecuteAsync(helper, """
                CREATE TABLE "TypedItems" (
                    "Id" bigint PRIMARY KEY,
                    "Name" text NOT NULL,
                    "Active" boolean NOT NULL,
                    "Score" numeric(18,4) NOT NULL,
                    "Ratio" double precision NOT NULL,
                    "CreatedAt" timestamp without time zone NOT NULL,
                    "UpdatedAt" timestamptz NOT NULL,
                    "Ticket" uuid NOT NULL,
                    "Payload" bytea NOT NULL,
                    "Status" integer NOT NULL,
                    "MaybeName" text,
                    "MaybeCount" integer
                )
                """);

            GenericRepository<TypedItem> repo = new(helper, "TypedItems");
            TypedItem entity = new()
            {
                Id = 42,
                Name = "typed",
                Active = true,
                Score = 123.4567m,
                Ratio = 1.5,
                CreatedAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Unspecified),
                UpdatedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
                Ticket = Guid.Parse("11111111-2222-3333-4444-555555555555"),
                Payload = new byte[] { 1, 2, 3, 255 },
                Status = ItemStatus.Active,
                MaybeName = null,
                MaybeCount = null
            };

            await repo.AddAsync(entity);
            TypedItem? loaded = await repo.GetByIdAsync(42);
            Assert.NotNull(loaded);
            Assert.Equal(entity.Name, loaded.Name);
            Assert.True(loaded.Active);
            Assert.Equal(entity.Score, loaded.Score);
            Assert.Equal(entity.Ratio, loaded.Ratio);
            Assert.Equal(entity.CreatedAt.Ticks, loaded.CreatedAt.Ticks);
            Assert.Equal(entity.UpdatedAt.UtcDateTime, loaded.UpdatedAt.UtcDateTime);
            Assert.Equal(entity.Ticket, loaded.Ticket);
            Assert.Equal(entity.Payload, loaded.Payload);
            Assert.Equal(ItemStatus.Active, loaded.Status);
            Assert.Null(loaded.MaybeName);
            Assert.Null(loaded.MaybeCount);

            TypedItem nullable = new()
            {
                Id = 43,
                Name = "nullable",
                Active = false,
                Score = 0m,
                Ratio = 0d,
                CreatedAt = new DateTime(2026, 2, 3, 4, 5, 6, DateTimeKind.Unspecified),
                UpdatedAt = new DateTimeOffset(2026, 2, 3, 4, 5, 6, TimeSpan.FromHours(2)),
                Ticket = Guid.NewGuid(),
                Payload = Array.Empty<byte>(),
                Status = ItemStatus.Inactive,
                MaybeName = "present",
                MaybeCount = 7
            };
            await repo.AddAsync(nullable);
            TypedItem? reloaded = await repo.GetByIdAsync(43);
            Assert.NotNull(reloaded);
            Assert.Equal("present", reloaded.MaybeName);
            Assert.Equal(7, reloaded.MaybeCount);
            Assert.Equal(ItemStatus.Inactive, reloaded.Status);
        }

        private static async Task<List<int>> PageIdsAsync(GenericRepository<IntegrationItem> repo, bool descending)
        {
            List<int> ids = new();
            int? after = null;
            while (true)
            {
                List<IntegrationItem> page = await repo.GetPagedAsync(5, after, descending: descending);
                if (page.Count == 0)
                {
                    break;
                }

                ids.AddRange(page.Select(item => item.Id));
                after = page[^1].Id;
                if (page.Count < 5)
                {
                    break;
                }
            }

            return ids;
        }
    }

    /// <summary>The status column's enum type.</summary>
    public enum ItemStatus
    {
        /// <summary>The unknown status.</summary>
        Unknown = 0,

        /// <summary>The item is active.</summary>
        Active = 1,

        /// <summary>The item is inactive.</summary>
        Inactive = 2
    }

    /// <summary>
    /// An entity covering the supported SQL types and a get-only computed property.
    /// </summary>
    public class TypedItem
    {
        /// <summary>A boolean column.</summary>
        public bool Active { get; set; }

        /// <summary>A timestamp without time zone column.</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>A computed value that must not be mapped to a column.</summary>
        public int DoubleValue => (int)(Id % 1000);

        /// <summary>The primary key.</summary>
        public long Id { get; set; }

        /// <summary>An optional integer column.</summary>
        public int? MaybeCount { get; set; }

        /// <summary>An optional text column.</summary>
        public string? MaybeName { get; set; }

        /// <summary>A text column.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>A binary column.</summary>
        public byte[] Payload { get; set; } = Array.Empty<byte>();

        /// <summary>A floating-point column.</summary>
        public double Ratio { get; set; }

        /// <summary>A numeric column.</summary>
        public decimal Score { get; set; }

        /// <summary>An integer-backed enum column.</summary>
        public ItemStatus Status { get; set; }

        /// <summary>A UUID column.</summary>
        public Guid Ticket { get; set; }

        /// <summary>A timestamp with time zone column.</summary>
        public DateTimeOffset UpdatedAt { get; set; }
    }

    /// <summary>
    /// An entity whose property names are PostgreSQL reserved words.
    /// </summary>
    public class ReservedItem
    {
        /// <summary>A column named after a reserved word.</summary>
        public string Group { get; set; } = string.Empty;

        /// <summary>The primary key.</summary>
        public int Id { get; set; }

        /// <summary>A column with mixed case.</summary>
        public string MixedCase { get; set; } = string.Empty;

        /// <summary>A text column.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>A column named after a reserved word.</summary>
        public string Order { get; set; } = string.Empty;

        /// <summary>A column named after a reserved word.</summary>
        public string Select { get; set; } = string.Empty;

        /// <summary>A column named after a reserved word.</summary>
        public string User { get; set; } = string.Empty;
    }

    /// <summary>
    /// The integration entity used by the concurrency, paging, rollback and parameter tests.
    /// </summary>
    public class IntegrationItem
    {
        /// <summary>The primary key.</summary>
        public int Id { get; set; }

        /// <summary>A mutable text column.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>The optimistic-concurrency version.</summary>
        public int Version { get; set; }
    }

    /// <summary>
    /// Shared PostgreSQL fixture and helpers for the integration tests.
    /// </summary>
    internal static class PostgreSqlFixture
    {
        private static Task<bool>? _availability;

        /// <summary>The connection string from the environment, or null.</summary>
        public static string? ConnectionString => Environment.GetEnvironmentVariable("POSTGRES_CONNECTION_STRING");

        /// <summary>Creates a helper from the configured connection string.</summary>
        public static Task<PostgreSqlHelper> CreateHelperAsync(string? extraOptions = null)
        {
            string? connectionString = ConnectionString;
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("The PostgreSQL connection string is not configured.");
            }

            PostgreSqlHelper helper = string.IsNullOrWhiteSpace(extraOptions)
                ? new PostgreSqlHelper(connectionString)
                : new PostgreSqlHelper(connectionString + ";" + extraOptions);
            return Task.FromResult(helper);
        }

        /// <summary>Executes a non-query with no parameters.</summary>
        public static Task<int> ExecuteAsync(PostgreSqlHelper helper, string sql)
        {
            return helper.ExecuteNonQueryAsync(sql, Array.Empty<PgParameter>());
        }

        /// <summary>Skips the test when no reachable PostgreSQL is configured.</summary>
        public static async Task SkipIfUnavailableAsync()
        {
            Skip.IfNot(await IsAvailableAsync(), "PostgreSQL is not available.");
        }

        private static async Task<bool> CheckAsync()
        {
            string? connectionString = ConnectionString;
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return false;
            }

            try
            {
                await using PostgreSqlHelper helper = new PostgreSqlHelper(connectionString);
                return await helper.TestConnectionAsync();
            }
            catch (Exception ex) when (ex is NpgsqlException or TimeoutException or ArgumentException or InvalidOperationException)
            {
                LogMessage.Warning("PostgreSqlAcceptanceTests: PostgreSQL is unavailable.", ex);
                return false;
            }
        }

        private static async Task<bool> IsAvailableAsync()
        {
            if (_availability != null)
            {
                return await _availability;
            }

            _availability = CheckAsync();
            return await _availability;
        }
    }
}