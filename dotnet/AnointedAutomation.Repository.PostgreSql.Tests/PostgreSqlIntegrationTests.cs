// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using AnointedAutomation.Repository.PostgreSql;
using Npgsql;
using System;
using System.Globalization;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.PostgreSql.Tests
{
    /// <summary>
    /// Integration tests that run against a live PostgreSQL instance when one is available.
    /// They are skipped automatically when no server can be reached.
    /// </summary>
    public class PostgreSqlIntegrationTests
    {
        /// <summary>True when a PostgreSQL server is reachable with the configured connection string.</summary>
        private static readonly bool DatabaseAvailable = CheckDatabase();

        /// <summary>The connection string, taken from the POSTGRES_CONNECTION_STRING environment variable.</summary>
        private static string? ConnectionString => Environment.GetEnvironmentVariable("POSTGRES_CONNECTION_STRING");

        [SkippableFact]
        public async Task Transaction_Rollback_LeavesNoRow()
        {
            Skip.IfNot(DatabaseAvailable, "PostgreSQL is not available.");
            string? connectionString = ConnectionString;
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("The PostgreSQL connection string is not configured.");
            }

            await using PostgreSqlHelper helper = new PostgreSqlHelper(connectionString);
            await helper.ExecuteNonQueryAsync("DROP TABLE IF EXISTS \"IntegrationItems\"", Array.Empty<PgParameter>()).ConfigureAwait(false);
            await helper.ExecuteNonQueryAsync(
                "CREATE TABLE \"IntegrationItems\" (\"Id\" integer PRIMARY KEY, \"Name\" text, \"Version\" integer NOT NULL DEFAULT 0)",
                Array.Empty<PgParameter>()).ConfigureAwait(false);

            IPostgreSqlTransaction transaction = await helper.BeginTransactionAsync().ConfigureAwait(false);
            await transaction.ExecuteNonQueryAsync(
                "INSERT INTO \"IntegrationItems\" (\"Id\", \"Name\", \"Version\") VALUES (1, 'x', 1)",
                Array.Empty<PgParameter>()).ConfigureAwait(false);
            await transaction.RollbackAsync().ConfigureAwait(false);

            object? result = await helper.ExecuteScalarAsync<object>("SELECT count(*) FROM \"IntegrationItems\"", Array.Empty<PgParameter>()).ConfigureAwait(false);
            long count = result == null || result == DBNull.Value ? 0 : Convert.ToInt64(result, CultureInfo.InvariantCulture);
            Assert.Equal(0, count);

            await helper.ExecuteNonQueryAsync("DROP TABLE IF EXISTS \"IntegrationItems\"", Array.Empty<PgParameter>()).ConfigureAwait(false);
        }

        [SkippableFact]
        public async Task UpdateAsync_VersionConcurrency_IncrementsAndDetectsConflict()
        {
            Skip.IfNot(DatabaseAvailable, "PostgreSQL is not available.");
            string? connectionString = ConnectionString;
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("The PostgreSQL connection string is not configured.");
            }

            await using PostgreSqlHelper helper = new PostgreSqlHelper(connectionString);
            await CreateItemsTableAsync(helper).ConfigureAwait(false);
            GenericRepository<IntegrationItem> repo = new GenericRepository<IntegrationItem>(helper, "IntegrationItems");

            await repo.AddAsync(new IntegrationItem { Id = 1, Name = "first", Version = 1 }).ConfigureAwait(false);

            IntegrationItem updated = new IntegrationItem { Id = 1, Name = "updated", Version = 1 };
            int affected = await repo.UpdateAsync(updated, useConcurrency: true).ConfigureAwait(false);

            Assert.Equal(1, affected);

            IntegrationItem? reloaded = await repo.GetByIdAsync(1).ConfigureAwait(false);
            Assert.NotNull(reloaded);
            Assert.Equal(2, reloaded.Version);

            int staleAffected = await repo.UpdateAsync(new IntegrationItem { Id = 1, Name = "stale", Version = 1 }, useConcurrency: true).ConfigureAwait(false);
            Assert.Equal(0, staleAffected);

            await helper.ExecuteNonQueryAsync("DROP TABLE IF EXISTS \"IntegrationItems\"", Array.Empty<PgParameter>()).ConfigureAwait(false);
        }

        private static bool CheckDatabase()
        {
            string? connectionString = ConnectionString;
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return false;
            }

            try
            {
                PostgreSqlHelper helper = new PostgreSqlHelper(connectionString);
                bool result = helper.TestConnectionAsync().GetAwaiter().GetResult();
                helper.DisposeAsync().GetAwaiter().GetResult();
                return result;
            }
            catch (Npgsql.NpgsqlException ex)
            {
                LogMessage.Warning("PostgreSqlIntegrationTests.CheckDatabase: PostgreSQL is unavailable.", ex);
                return false;
            }
            catch (TimeoutException ex)
            {
                LogMessage.Warning("PostgreSqlIntegrationTests.CheckDatabase: PostgreSQL is unavailable.", ex);
                return false;
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("PostgreSqlIntegrationTests.CheckDatabase: PostgreSQL is unavailable.", ex);
                return false;
            }
            catch (InvalidOperationException ex)
            {
                LogMessage.Warning("PostgreSqlIntegrationTests.CheckDatabase: PostgreSQL is unavailable.", ex);
                return false;
            }
        }

        private static async Task CreateItemsTableAsync(PostgreSqlHelper helper)
        {
            await helper.ExecuteNonQueryAsync("DROP TABLE IF EXISTS \"IntegrationItems\"", Array.Empty<PgParameter>()).ConfigureAwait(false);
            await helper.ExecuteNonQueryAsync(
                "CREATE TABLE \"IntegrationItems\" (\"Id\" integer PRIMARY KEY, \"Name\" text, \"Version\" integer NOT NULL DEFAULT 0)",
                Array.Empty<PgParameter>()).ConfigureAwait(false);
        }

        /// <summary>
        /// An entity used by the integration tests.
        /// </summary>
        public class IntegrationItem
        {
            /// <summary>The primary key.</summary>
            public int Id { get; set; }

            /// <summary>A mutable text column.</summary>
            public string? Name { get; set; }

            /// <summary>The optimistic-concurrency version.</summary>
            public int Version { get; set; }

            /// <summary>Returns twice the version, used to keep this type from being treated as a duplicate model.</summary>
            public int DoubleVersion() => Version * 2;
        }
    }
}