// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using AnointedAutomation.Repository.MySql;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for MySQL adapter safety and mapping.</summary>
    public sealed class MySqlRecordIOTests
    {
        /// <summary>Proves identifiers are allowlisted and quoted so arbitrary SQL/table names are rejected.</summary>
        [Fact]
        public void MySqlIdentifier_RejectsUnsafeNames()
        {
            Assert.Throws<ArgumentException>(() => new MySqlRecordSource(new MySqlHelper(), null, "users;drop table", new List<string> { "id" }, "id"));
            Assert.Throws<ArgumentException>(() => new MySqlRecordSource(new MySqlHelper(), null, "users", new List<string> { "id", "name bad" }, "id"));
            Assert.Throws<ArgumentException>(() => new MySqlRecordTarget(new MySqlHelper(), null, "users", new List<string> { "id" }, "id;--"));
        }

        /// <summary>Proves a duplicate-key upsert statement binds values and never interpolates field data into SQL.</summary>
        [Fact]
        public async Task MySqlTarget_BuildsParameterizedUpsert()
        {
            FakeMySqlHelper helper = new FakeMySqlHelper();
            MySqlRecordTarget target = new MySqlRecordTarget(helper, "sales", "people", new List<string> { "id", "name" }, "id");
            List<MigrationRecord> batch = new List<MigrationRecord>
            {
                new MigrationRecord("a'b", new Dictionary<string, FieldValue>
                {
                    ["id"] = FieldValue.FromString("a'b"),
                    ["name"] = FieldValue.FromString("x; DROP TABLE people"),
                }, 1),
            };
            IReadOnlyList<RecordOutcome> outcomes = await target.WriteBatchAsync(batch, false, System.Threading.CancellationToken.None);
            Assert.Equal(RecordOutcomeKind.Written, outcomes[0].Kind);
            SqlCall call = Assert.Single(helper.SqlCalls);
            Assert.Contains("INSERT INTO `sales`.`people`", call.Sql, StringComparison.Ordinal);
            Assert.Contains("ON DUPLICATE KEY UPDATE `name` = VALUES(`name`)", call.Sql, StringComparison.Ordinal);
            Assert.Contains("{0}", call.Sql, StringComparison.Ordinal);
            Assert.DoesNotContain("a'b", call.Sql, StringComparison.Ordinal);
            Assert.DoesNotContain("DROP TABLE", call.Sql, StringComparison.Ordinal);
            Assert.Equal(new object[] { "a'b", "x; DROP TABLE people" }, call.Parameters);
        }

        /// <summary>Proves dry-run quarantines missing keys, unknown columns and unsupported ObjectId without executing SQL.</summary>
        [Fact]
        public async Task MySqlTarget_DryRun_ValidatesWithoutExecutingSql()
        {
            FakeMySqlHelper helper = new FakeMySqlHelper();
            MySqlRecordTarget target = new MySqlRecordTarget(helper, null, "people", new List<string> { "id", "name", "oid" }, "id");
            List<MigrationRecord> batch = new List<MigrationRecord>
            {
                new MigrationRecord("1", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("1"), ["name"] = FieldValue.FromString("A") }, 1),
                new MigrationRecord("missing", new Dictionary<string, FieldValue> { ["name"] = FieldValue.FromString("A") }, 2),
                new MigrationRecord("2", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("2"), ["extra"] = FieldValue.FromString("x") }, 3),
                new MigrationRecord("3", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("3"), ["oid"] = FieldValue.FromObjectId("64b7f0f0f0f0f0f0f0f0f0f0") }, 4),
            };
            IReadOnlyList<RecordOutcome> outcomes = await target.WriteBatchAsync(batch, true, System.Threading.CancellationToken.None);
            Assert.Equal(RecordOutcomeKind.WouldWrite, outcomes[0].Kind);
            Assert.Equal(RecordOutcomeKind.Quarantined, outcomes[1].Kind);
            Assert.Equal(RecordOutcomeKind.Quarantined, outcomes[2].Kind);
            Assert.Equal(RecordOutcomeKind.Quarantined, outcomes[3].Kind);
            Assert.Empty(helper.SqlCalls);
        }

        /// <summary>Proves a transaction failure marks the whole batch unknown and does not report rows as written.</summary>
        [Fact]
        public async Task MySqlTarget_TransactionFailure_ReportsUnknownWholeBatch()
        {
            FakeMySqlHelper helper = new FakeMySqlHelper(failOnCall: 2);
            MySqlRecordTarget target = new MySqlRecordTarget(helper, null, "people", new List<string> { "id", "name" }, "id");
            List<MigrationRecord> batch = new List<MigrationRecord>
            {
                new MigrationRecord("1", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("1"), ["name"] = FieldValue.FromString("A") }, 1),
                new MigrationRecord("2", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("2"), ["name"] = FieldValue.FromString("B") }, 2),
                new MigrationRecord("3", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("3"), ["name"] = FieldValue.FromString("C") }, 3),
            };
            IReadOnlyList<RecordOutcome> outcomes = await target.WriteBatchAsync(batch, false, System.Threading.CancellationToken.None);
            Assert.True(helper.RolledBack);
            Assert.Equal(3, outcomes.Count);
            Assert.All(outcomes, outcome => Assert.Equal(RecordOutcomeKind.UnknownOutcome, outcome.Kind));
            Assert.Single(helper.SqlCalls);
        }

        /// <summary>Proves parameter conversion maps absent/null to DBNull and preserves decimal, double, binary and json values.</summary>
        [Fact]
        public void MySqlValueCodec_MapsParameterValues()
        {
            Assert.Equal(DBNull.Value, MySqlValueCodec.ToDbParameterValue(FieldValue.Null()));
            Assert.Equal(DBNull.Value, MySqlValueCodec.ToDbParameterValue(FieldValue.Absent()));
            Assert.Equal(1.23m, MySqlValueCodec.ToDbParameterValue(FieldValue.FromDecimal(1.23m)));
            Assert.Equal(1.23d, MySqlValueCodec.ToDbParameterValue(FieldValue.FromDouble(1.23d)));
            Assert.Equal("abc", MySqlValueCodec.ToDbParameterValue(FieldValue.FromString("abc")));
            Assert.IsType<byte[]>(MySqlValueCodec.ToDbParameterValue(FieldValue.FromBinary(new byte[] { 1 })));
        }

        /// <summary>Proves DB value mapping preserves null, decimal, double, datetime, bytes, guid and string without lossy defaults.</summary>
        [Fact]
        public void MySqlValueCodec_MapsTypedValues()
        {
            Assert.Equal(FieldValueKind.Null, MySqlValueCodec.FromDbValue(DBNull.Value).Kind);
            Assert.Equal(12.34m, (decimal)MySqlValueCodec.FromDbValue(12.34m).Value!);
            FieldValue dbl = MySqlValueCodec.FromDbValue(1.23456789012345d);
            Assert.Equal(FieldValueKind.Double, dbl.Kind);
            Assert.Equal(1.23456789012345d, (double)dbl.Value!);
            FieldValue dt = MySqlValueCodec.FromDbValue(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc));
            Assert.Equal(FieldValueKind.DateTimeOffset, dt.Kind);
            Assert.Equal(TimeSpan.Zero, ((DateTimeOffset)dt.Value!).Offset);
            FieldValue bytes = MySqlValueCodec.FromDbValue(new byte[] { 9, 8 });
            Assert.Equal(new byte[] { 9, 8 }, (byte[])bytes.Value!);
            FieldValue guid = MySqlValueCodec.FromDbValue(Guid.Parse("00112233-4455-6677-8899-aabbccddeeff"));
            Assert.Equal("00112233-4455-6677-8899-aabbccddeeff", (string)guid.Value!);
        }

        private sealed class FakeMySqlHelper : IMySqlHelper
        {
            private readonly int _failOnCall;
            private int _calls;

            public FakeMySqlHelper(int failOnCall = 0)
            {
                _failOnCall = failOnCall;
            }

            public string? ConnectionString { get; set; }
            public DbContext Database { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public string? DbName { get; set; }
            public bool RolledBack { get; private set; }
            public List<SqlCall> SqlCalls { get; } = new List<SqlCall>();

            public Task<bool> AnyAsync<T>(Expression<Func<T, bool>>? predicate = null) where T : class
            {
                _ = predicate;
                throw new NotSupportedException();
            }

            public Task<int> CountAsync<T>(Expression<Func<T, bool>>? predicate = null) where T : class
            {
                _ = predicate;
                throw new NotSupportedException();
            }

            public Task<T> CreateAsync<T>(T entity) where T : class
            {
                _ = entity;
                throw new NotSupportedException();
            }

            public DbContext CreateDbContext(string connectionString)
            {
                _ = connectionString;
                throw new NotSupportedException();
            }

            public Task<bool> DeleteAsync<T>(object id) where T : class
            {
                _ = id;
                throw new NotSupportedException();
            }

            public async Task ExecuteInTransactionAsync(Func<Task> action)
            {
                try
                {
                    await action().ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    RolledBack = true;
                    AnointedAutomation.Logging.LogMessage.Warning("FakeMySqlHelper.ExecuteInTransactionAsync simulated rollback; rethrowing.", ex);
                    throw;
                }
            }

            public Task<int> ExecuteRawSqlAsync(string sql, params object[] parameters)
            {
                _calls++;
                if (_failOnCall > 0 && _calls == _failOnCall)
                {
                    throw new InvalidOperationException("Injected SQL failure.");
                }
                SqlCalls.Add(new SqlCall(sql, (object[])parameters.Clone()));
                return Task.FromResult(1);
            }

            public Task<bool> ExistsAsync<T>(Expression<Func<T, bool>> predicate) where T : class
            {
                _ = predicate;
                throw new NotSupportedException();
            }

            public Task<T?> FirstOrDefaultAsync<T>(Expression<Func<T, bool>> predicate) where T : class
            {
                _ = predicate;
                throw new NotSupportedException();
            }

            public Task<List<T>> GetAllAsync<T>() where T : class
            {
                throw new NotSupportedException();
            }

            public Task<T?> GetByIdAsync<T>(object id) where T : class
            {
                _ = id;
                throw new NotSupportedException();
            }

            public Task<List<T>> GetFilteredAsync<T>(Expression<Func<T, bool>> predicate) where T : class
            {
                _ = predicate;
                throw new NotSupportedException();
            }

            public Task<List<T>> GetOrderedAsync<T, TKey>(Expression<Func<T, TKey>> orderBy, bool descending, Expression<Func<T, bool>>? predicate = null) where T : class
            {
                _ = orderBy;
                _ = descending;
                _ = predicate;
                throw new NotSupportedException();
            }

            public Task<List<T>> GetPagedAsync<T, TKey>(Expression<Func<T, bool>>? predicate, Expression<Func<T, TKey>> orderBy, bool descending, int skip, int take) where T : class
            {
                _ = predicate;
                _ = orderBy;
                _ = descending;
                _ = skip;
                _ = take;
                throw new NotSupportedException();
            }

            public List<string>? GetTableNames()
            {
                throw new NotSupportedException();
            }

            public Task<List<TResult>> SelectAsync<T, TResult>(Expression<Func<T, bool>>? predicate, Expression<Func<T, TResult>> selector) where T : class
            {
                _ = predicate;
                _ = selector;
                throw new NotSupportedException();
            }

            public bool TestConnection()
            {
                throw new NotSupportedException();
            }

            public Task<T> UpdateAsync<T>(T entity) where T : class
            {
                _ = entity;
                throw new NotSupportedException("UpdateAsync is not supported by the fake.");
            }
        }

        private sealed record SqlCall(string Sql, object[] Parameters);
    }
}
