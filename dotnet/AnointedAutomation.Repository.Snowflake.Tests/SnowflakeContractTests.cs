// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.Snowflake.Tests;

public class SnowflakeParameterTests
{
    [Fact]
    public void ApplyTo_SetsNameTypeAndMetadata()
    {
        SnowflakeParameter parameter = SnowflakeParameter.FromValue(
            "@p",
            123.45m,
            precision: 10,
            scale: 2);
        FakeParameter target = new FakeParameter();
        parameter.ApplyTo(target);
        Assert.Equal("@p", target.ParameterName);
        Assert.Equal(DbType.Decimal, target.DbType);
        Assert.Equal(123.45m, target.Value);
        Assert.Equal(10, target.Precision);
        Assert.Equal(2, target.Scale);
    }

    [Fact]
    public void FromValue_InfersTypesAndDecimalPrecision()
    {
        SnowflakeParameter integer = SnowflakeParameter.FromValue("@p", 123L);
        Assert.Equal(SnowflakeType.Int64, integer.Type);
        Assert.Equal(DbType.Int64, integer.DbType);

        SnowflakeParameter decimalParameter = SnowflakeParameter.FromValue("@p", 123.45m);
        Assert.Equal(SnowflakeType.Decimal, decimalParameter.Type);
        Assert.Equal<byte?>(5, decimalParameter.Precision);
        Assert.Equal<byte?>(2, decimalParameter.Scale);
    }

    [Fact]
    public void FromValue_NullRequiresExplicitType()
    {
        Assert.Throws<ArgumentException>(() => SnowflakeParameter.FromValue("@p", null));
        SnowflakeParameter parameter = SnowflakeParameter.FromValue("@p", null, SnowflakeType.Text);
        Assert.Null(parameter.Value);
        Assert.Equal(DbType.String, parameter.DbType);
    }

    [Fact]
    public void FromValue_RejectsIncompatibleType()
    {
        Assert.Throws<InvalidCastException>(() => SnowflakeParameter.FromValue("@p", 1L, SnowflakeType.Text));
        Assert.Throws<NotSupportedException>(() => SnowflakeParameter.FromValue("@p", new object()));
    }
    [Fact]
    public void FromValue_UsesExplicitVariantTypeName()
    {
        SnowflakeParameter parameter = SnowflakeParameter.FromValue("@p", "{\"a\":1}", SnowflakeType.Variant);
        Assert.Equal(SnowflakeType.Variant, parameter.Type);
        Assert.Equal("VARIANT", parameter.TypeName);
        Assert.Equal(DbType.Object, parameter.DbType);
    }


}

public class SnowflakeValueConverterTests
{
    [Fact]
    public void Convert_ConvertsTextAndTemporalValues()
    {
        Assert.Equal(42, SnowflakeValueConverter.Convert<int>("42"));
        Assert.Equal(Guid.Parse("11111111-1111-1111-1111-111111111111"), SnowflakeValueConverter.Convert<Guid>("11111111-1111-1111-1111-111111111111"));
        DateTimeOffset offset = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        Assert.Equal(offset.DateTime, SnowflakeValueConverter.Convert<DateTime>(offset));
        Assert.Equal(offset, SnowflakeValueConverter.Convert<DateTimeOffset>(offset.DateTime));
    }

    [Fact]
    public void Convert_HandlesNullAndNullableTargets()
    {
        Assert.Null(SnowflakeValueConverter.Convert<int?>(null));
        Assert.Null(SnowflakeValueConverter.Convert<string>(DBNull.Value));
        Assert.Throws<InvalidOperationException>(() => SnowflakeValueConverter.Convert<int>(null));
    }
}

public class SnowflakeIdentifierExtensionTests
{
    [Fact]
    public void Literal_EscapesEmbeddedSingleQuotes()
    {
        Assert.Equal("'a''b'", SnowflakeIdentifier.Literal("a'b"));
    }

    [Fact]
    public void QuoteQualified_AcceptsOneToThreeParts()
    {
        Assert.Equal("\"DB\".\"SCH\".\"TBL\"", SnowflakeIdentifier.QuoteQualified("DB.SCH.TBL"));
        Assert.Equal("\"TBL\"", SnowflakeIdentifier.QuoteQualified("TBL"));
    }

    [Fact]
    public void QuoteQualified_RejectsFourParts()
    {
        Assert.Throws<ArgumentException>(() => SnowflakeIdentifier.QuoteQualified("A.B.C.D"));
    }
}

public class SnowflakeExecutionResultTests
{
    [Fact]
    public void Succeeded_AndTags_Work()
    {
        SnowflakeExecutionResult result = new SnowflakeExecutionResult(
            SnowflakeQueryOutcome.Succeeded,
            queryId: "q2",
            rowsAffected: 3,
            tags: new[] { "job" });
        Assert.True(result.Succeeded);
        Assert.Equal(3, result.RowsAffected);
        Assert.Equal("q2", result.QueryId);
        Assert.Equal("job", result.Tags[0]);
    }

    [Fact]
    public void ThrowIfFailed_ThrowsWithResultMetadata()
    {
        SnowflakeExecutionResult failed = new SnowflakeExecutionResult(
            SnowflakeQueryOutcome.KnownFailed,
            queryId: "q1",
            errorCode: "42000",
            errorMessage: "bad",
            rowsAffected: 0);
        SnowflakeQueryException exception = Assert.Throws<SnowflakeQueryException>(() => failed.ThrowIfFailed());
        Assert.Same(failed, exception.Result);
        Assert.Equal("q1", exception.QueryId);
        Assert.Equal("42000", exception.ErrorCode);
    }
}

public class SnowflakeSessionContractTests
{

    private const string AaDuplicateLiteral1 = "SELECT";
    private const string AaDuplicateLiteral2 = "SELECT ID FROM T";
    private const string AaDuplicateLiteral3 = "UPDATE";
    private const string AaDuplicateLiteral4 = "MERGE INTO";
    private const string AaDuplicateLiteral5 = "merge-q1";
    [Fact]
    public async Task DeleteAsync_DeletesByBoundKey()
    {
        FakeConnection connection = CreateConnection();
        connection.Handler = command => command.CommandText.StartsWith("DELETE", StringComparison.Ordinal)
            ? new FakeCommandResult(rowsAffected: 1)
            : new FakeCommandResult(queryId: "ok");
        SnowflakeSession session = CreateSession(connection);

        int rows = await SnowflakeDml.DeleteAsync(
            session,
            "T",
            "ID",
            9L,
            new SnowflakeCommandOptions(30, 60),
            CancellationToken.None);

        Assert.Equal(1, rows);
        FakeCommand command = FindCommand(connection, "DELETE FROM");
        Assert.Equal("DELETE FROM \"T\" WHERE \"ID\" = @p0", command.CommandText);
        Assert.Equal(9L, Convert.ToInt64(FindParameter(command, "@p0").Value, CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task DetectTableCapabilitiesAsync_ReadsMetadataAndRejectsQualifiedName()
    {
        FakeConnection connection = CreateConnection();
        connection.Handler = command => command.CommandText.Contains("IS_HYBRID", StringComparison.Ordinal)
            ? new FakeCommandResult(scalar: true)
            : new FakeCommandResult(queryId: "ok");
        SnowflakeSession session = CreateSession(connection);

        SnowflakeTableCapabilities capabilities = await session.DetectTableCapabilitiesAsync("TBL");
        Assert.Equal(SnowflakeTableKind.Hybrid, capabilities.Kind);
        Assert.True(capabilities.IsKnown);
        Assert.True(capabilities.EnforcedUniqueConstraints);

        Assert.Throws<ArgumentException>(() => session.DetectTableCapabilitiesAsync("DB.SCH.TBL").GetAwaiter().GetResult());
    }

    [Fact]
    public async Task ExecuteScalarAsync_NullIntoNonNullable_ThrowsAndNullableReturnsNull()
    {
        FakeConnection connection = CreateConnection();
        connection.Handler = command => command.CommandText.StartsWith(AaDuplicateLiteral1, StringComparison.Ordinal)
            ? new FakeCommandResult(
                scalar: null,
                reader: new FakeDataReader(new object[][]
                {
                    new object[] { DBNull.Value }
                }))
            : new FakeCommandResult(queryId: "ok");
        SnowflakeSession session = CreateSession(connection);

        await Assert.ThrowsAsync<InvalidOperationException>(() => session.ExecuteScalarAsync<int>("SELECT V FROM T", Array.Empty<SnowflakeParameter>()));
        Assert.Null(await session.ExecuteScalarAsync<int?>("SELECT V FROM T", Array.Empty<SnowflakeParameter>()));
    }

    [Fact]
    public async Task ExecuteScalarAsync_ReturnsSingleValueAndRejectsExtraRows()
    {
        FakeConnection connection = CreateConnection();
        connection.Handler = command => command.CommandText.StartsWith(AaDuplicateLiteral1, StringComparison.Ordinal)
            ? new FakeCommandResult(
                scalar: 7L,
                reader: new FakeDataReader(new object[][]
                {
                    new object[] { 7L },
                    new object[] { 8L }
                }))
            : new FakeCommandResult(queryId: "ok");
        SnowflakeSession session = CreateSession(connection);

        await Assert.ThrowsAsync<InvalidOperationException>(() => session.ExecuteScalarAsync<long>(AaDuplicateLiteral2, Array.Empty<SnowflakeParameter>()));
    }

    [Fact]
    public async Task ExecuteWithResultAsync_AppliesSettingsAndBindsParameters()
    {
        FakeConnection connection = CreateConnection();
        connection.Handler = command => command.CommandText.StartsWith(AaDuplicateLiteral3, StringComparison.Ordinal)
            ? new FakeCommandResult(rowsAffected: 3, queryId: "q1")
            : new FakeCommandResult(queryId: "ok");
        SnowflakeSession session = CreateSession(connection);
        SnowflakeCommandOptions options = new SnowflakeCommandOptions(5, 42, new[] { "job" }, "app", "tag");

        SnowflakeExecutionResult result = await session.ExecuteWithResultAsync(
            "UPDATE \"T\" SET \"NAME\" = @p0 WHERE \"ID\" = @p1",
            new[]
            {
                SnowflakeParameter.FromValue("@p0", "x"),
                SnowflakeParameter.FromValue("@p1", 7L)
            },
            options);

        Assert.True(result.Succeeded);
        Assert.Equal(3, result.RowsAffected);
        Assert.Equal("q1", result.QueryId);
        Assert.Contains(connection.Commands, command => string.Equals(command.CommandText, "ALTER SESSION SET STATEMENT_TIMEOUT_IN_SECONDS = 42", StringComparison.Ordinal));
        Assert.Contains(connection.Commands, command => string.Equals(command.CommandText, "ALTER SESSION SET APPLICATION_NAME = 'app'", StringComparison.Ordinal));
        Assert.Contains(connection.Commands, command => string.Equals(command.CommandText, "ALTER SESSION SET QUERY_TAG = 'tag'", StringComparison.Ordinal));
        FakeCommand update = FindCommand(connection, AaDuplicateLiteral3);
        Assert.Equal(2, update.Parameters.Count);
        Assert.Equal("x", update.Parameters[0].Value);
        Assert.Equal(7L, Convert.ToInt64(update.Parameters[1].Value, CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task ExecuteWithResultAsync_CancelAfterSubmission_ReturnsPartialUnknown()
    {
        FakeConnection connection = CreateConnection();
        using CancellationTokenSource source = new CancellationTokenSource();
        connection.Handler = command =>
        {
            if (command.CommandText.StartsWith("ALTER SESSION", StringComparison.Ordinal))
            {
                return new FakeCommandResult(queryId: "ok");
            }

            source.Cancel();
            throw new OperationCanceledException();
        };
        SnowflakeSession session = CreateSession(connection);

        SnowflakeExecutionResult result = await session.ExecuteWithResultAsync(
            "CANCEL ME",
            Array.Empty<SnowflakeParameter>(),
            cancellationToken: source.Token);

        Assert.Equal(SnowflakeQueryOutcome.PartialUnknown, result.Outcome);
        Assert.NotNull(result.SourceException);
        Assert.Contains("after submission", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExecuteWithResultAsync_CancelBeforeSubmission_ReturnsNotSubmitted()
    {
        FakeConnection connection = CreateConnection();
        SnowflakeSession session = CreateSession(connection);
        using CancellationTokenSource source = new CancellationTokenSource();
        await source.CancelAsync();

        SnowflakeExecutionResult result = await session.ExecuteWithResultAsync(
            "SELECT 1",
            Array.Empty<SnowflakeParameter>(),
            cancellationToken: source.Token);

        Assert.Equal(SnowflakeQueryOutcome.NotSubmitted, result.Outcome);
        Assert.Empty(connection.Commands);
        Assert.Contains("canceled before submission", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExecuteWithResultAsync_DbExceptionWithoutCode_ReturnsUnknown()
    {
        FakeConnection connection = CreateConnection();
        connection.Handler = command => command.CommandText.StartsWith("FAIL", StringComparison.Ordinal)
            ? new FakeCommandResult(error: new FakeDbException("boom", null))
            : new FakeCommandResult(queryId: "ok");
        SnowflakeSession session = CreateSession(connection);

        SnowflakeExecutionResult result = await session.ExecuteWithResultAsync(
            "FAIL",
            Array.Empty<SnowflakeParameter>());

        Assert.Equal(SnowflakeQueryOutcome.Unknown, result.Outcome);
        Assert.Null(result.ErrorCode);
    }
    [Fact]
    public async Task ExecuteWithResultAsync_DbException_KeepsCodeAndRedactsSecret()
    {
        FakeConnection connection = CreateConnection();
        connection.Handler = command => command.CommandText.StartsWith("FAIL", StringComparison.Ordinal)
            ? new FakeCommandResult(error: new FakeDbException("password=secret bad", "42000"))
            : new FakeCommandResult(queryId: "ok");
        SnowflakeSession session = CreateSession(connection);

        SnowflakeExecutionResult result = await session.ExecuteWithResultAsync(
            "FAIL",
            Array.Empty<SnowflakeParameter>());

        Assert.Equal(SnowflakeQueryOutcome.KnownFailed, result.Outcome);
        Assert.Equal("42000", result.ErrorCode);
        Assert.Contains("password=***", result.ErrorMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("secret", result.ErrorMessage, StringComparison.Ordinal);
    }


    [Fact]
    public async Task InitializeAsync_AppliesContextAndVerifiesSession()
    {
        FakeConnection connection = CreateConnection();
        connection.Handler = command => command.CommandText.StartsWith("SELECT CURRENT_ACCOUNT()", StringComparison.Ordinal)
            ? Metadata("ACCT", "DB", "SCH", "ROLE", "WH")
            : new FakeCommandResult(queryId: "ok");
        SnowflakeSession session = CreateSession(connection);

        await session.InitializeAsync();

        string[] texts = new string[connection.Commands.Count];
        for (int index = 0; index < texts.Length; index++)
        {
            texts[index] = connection.Commands[index].CommandText;
        }

        string joined = string.Join("\n", texts);
        Assert.Contains("USE DATABASE \"DB\"", joined, StringComparison.Ordinal);
        Assert.Contains("USE SCHEMA \"SCH\"", joined, StringComparison.Ordinal);
        Assert.Contains("USE ROLE \"ROLE\"", joined, StringComparison.Ordinal);
        Assert.Contains("USE WAREHOUSE \"WH\"", joined, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InsertAsync_BindsRowsAndRejectsMalformedInput()
    {
        FakeConnection connection = CreateConnection();
        connection.Handler = command => command.CommandText.StartsWith("INSERT", StringComparison.Ordinal)
            ? new FakeCommandResult(rowsAffected: 2)
            : new FakeCommandResult(queryId: "ok");
        SnowflakeSession session = CreateSession(connection);

        int rows = await SnowflakeDml.InsertAsync(
            session,
            "T",
            new[] { "ID", "NAME" },
            new object?[][]
            {
                new object?[] { 1L, "a" },
                new object?[] { 2L, "b" }
            },
            new SnowflakeCommandOptions(30, 60),
            CancellationToken.None);

        Assert.Equal(2, rows);
        FakeCommand command = FindCommand(connection, "INSERT INTO");
        Assert.Equal("INSERT INTO \"T\" (\"ID\", \"NAME\") VALUES (@p0, @p1), (@p2, @p3)", command.CommandText);
        Assert.Equal(4, command.Parameters.Count);
        Assert.Equal("a", FindParameter(command, "@p1").Value);

        await Assert.ThrowsAsync<ArgumentException>(() => SnowflakeDml.InsertAsync(
            session,
            "T",
            Array.Empty<string>(),
            new object?[][] { new object?[] { 1L } },
            new SnowflakeCommandOptions(30, 60),
            CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(() => SnowflakeDml.InsertAsync(
            session,
            "T",
            new[] { "ID", "NAME" },
            new object?[][] { new object?[] { 1L } },
            new SnowflakeCommandOptions(30, 60),
            CancellationToken.None));
    }

    [Fact]
    public async Task KeysetQueryAsync_AppendsWhereOrderByAndLimit()
    {
        FakeConnection connection = CreateConnection();
        connection.Handler = command => command.CommandText.StartsWith(AaDuplicateLiteral1, StringComparison.Ordinal)
            ? new FakeCommandResult(reader: new FakeDataReader(Array.Empty<object[]>()))
            : new FakeCommandResult(queryId: "ok");
        SnowflakeSession session = CreateSession(connection);
        SnowflakeKeysetRequest request = new SnowflakeKeysetRequest(
            "SELECT ID, NAME FROM T",
            Array.Empty<SnowflakeParameter>(),
            "ID ASC",
            "ID",
            5,
            10);

        await session.KeysetQueryAsync<long>(request, reader => reader.GetInt64(0));

        FakeCommand command = FindCommand(connection, "SELECT ID, NAME FROM T WHERE");
        Assert.Equal(
            "SELECT ID, NAME FROM T WHERE \"ID\" > @snowflake_keyset_cursor ORDER BY ID ASC LIMIT @snowflake_max_rows",
            command.CommandText);
        Assert.Equal(5L, Convert.ToInt64(FindParameter(command, "@snowflake_keyset_cursor").Value, CultureInfo.InvariantCulture));
        Assert.Equal(10L, Convert.ToInt64(FindParameter(command, "@snowflake_max_rows").Value, CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task Merge_GeneratesIdempotentUpsertAndReplaysDeterministically()
    {
        FakeConnection connection = CreateConnection();
        connection.Handler = command => command.CommandText.StartsWith("SELECT COUNT(*) FROM (SELECT", StringComparison.Ordinal)
            ? new FakeCommandResult(scalar: 0)
            : new FakeCommandResult(queryId: AaDuplicateLiteral5);
        SnowflakeSession session = CreateSession(connection);
        SnowflakeMergeRequest<Row> request = CreateMergeRequest();

        SnowflakeMergeResult first = await session.MergeAsync(request);
        SnowflakeMergeResult second = await session.MergeAsync(request);

        Assert.True(first.Succeeded);
        Assert.Equal(2, first.SourceRows);
        Assert.Equal(0, first.TargetDuplicateCount);
        Assert.Equal(AaDuplicateLiteral5, first.QueryId);
        Assert.Equal(first.MergeSql, second.MergeSql);
        Assert.Contains(AaDuplicateLiteral4, first.MergeSql, StringComparison.Ordinal);
        Assert.Contains("WHEN MATCHED THEN UPDATE", first.MergeSql, StringComparison.Ordinal);
        Assert.Contains("WHEN NOT MATCHED THEN INSERT", first.MergeSql, StringComparison.Ordinal);
        Assert.Contains("@snowflake_merge_r0_c0", first.MergeSql, StringComparison.Ordinal);
        Assert.Contains("@snowflake_merge_r1_c1", first.MergeSql, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Merge_RejectsDuplicateSourceKeysAcrossBatchesBeforeDml()
    {
        FakeConnection connection = CreateConnection();
        SnowflakeSession session = CreateSession(connection);
        SnowflakeMergeRequest<Row> request = CreateMergeRequest(
            new List<IReadOnlyList<Row>>
            {
                new List<Row> { new Row(1, "a") },
                new List<Row> { new Row(1, "b") }
            });

        await Assert.ThrowsAsync<InvalidOperationException>(() => session.MergeAsync(request));
        Assert.DoesNotContain(connection.Commands, command => command.CommandText.StartsWith(AaDuplicateLiteral4, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Merge_RejectsDuplicateTargetKeysBeforeDml()
    {
        FakeConnection connection = CreateConnection();
        connection.Handler = command => command.CommandText.StartsWith("SELECT COUNT(*) FROM (SELECT", StringComparison.Ordinal)
            ? new FakeCommandResult(scalar: 1)
            : new FakeCommandResult(queryId: AaDuplicateLiteral5);
        SnowflakeSession session = CreateSession(connection);

        await Assert.ThrowsAsync<SnowflakeMergeTargetDuplicateException>(() => session.MergeAsync(CreateMergeRequest(auditTargetUniqueness: true)));
        Assert.DoesNotContain(connection.Commands, command => command.CommandText.StartsWith(AaDuplicateLiteral4, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Merge_RejectsNonHybridCapabilitiesBeforeDml()
    {
        FakeConnection connection = CreateConnection();
        SnowflakeSession session = CreateSession(connection);
        SnowflakeMergeRequest<Row> standard = CreateMergeRequest(capabilities: new SnowflakeTableCapabilities(SnowflakeTableKind.Standard));
        SnowflakeMergeRequest<Row> unknown = CreateMergeRequest(capabilities: new SnowflakeTableCapabilities(SnowflakeTableKind.Unknown));

        await Assert.ThrowsAsync<SnowflakeMergeCapabilityException>(() => session.MergeAsync(standard));
        await Assert.ThrowsAsync<SnowflakeMergeCapabilityException>(() => session.MergeAsync(unknown));
        Assert.Empty(connection.Commands);
    }

    [Fact]
    public async Task QueryAsync_BoundsRowsAndStreamAsync_StreamsRows()
    {
        FakeConnection connection = CreateConnection();
        connection.Handler = command => command.CommandText.StartsWith(AaDuplicateLiteral1, StringComparison.Ordinal)
            ? new FakeCommandResult(
                reader: new FakeDataReader(new object[][]
                {
                    new object[] { 1L },
                    new object[] { 2L },
                    new object[] { 3L }
                }))
            : new FakeCommandResult(queryId: "ok");
        SnowflakeSession session = CreateSession(connection);

        IReadOnlyList<long> bounded = await session.QueryAsync<long>(
            AaDuplicateLiteral2,
            Array.Empty<SnowflakeParameter>(),
            2,
            reader => reader.GetInt64(0));
        Assert.Equal(2, bounded.Count);
        Assert.Equal(1L, bounded[0]);
        Assert.Equal(2L, bounded[1]);

        List<long> streamed = new List<long>();
        await foreach (long row in session.StreamAsync<long>(
            AaDuplicateLiteral2,
            Array.Empty<SnowflakeParameter>(),
            2,
            reader => reader.GetInt64(0)))
        {
            streamed.Add(row);
        }

        Assert.Equal(2, streamed.Count);
        Assert.Equal(1L, streamed[0]);
        Assert.Equal(2L, streamed[1]);
    }

    [Fact]
    public async Task ResetAsync_ResetsThenReinitializes()
    {
        FakeConnection connection = CreateConnection();
        connection.Handler = command => command.CommandText.StartsWith("SELECT CURRENT_ACCOUNT()", StringComparison.Ordinal)
            ? Metadata("ACCT", "DB", "SCH", "ROLE", "WH")
            : new FakeCommandResult(queryId: "ok");
        SnowflakeSession session = CreateSession(connection);

        await session.ResetAsync();

        Assert.Equal("RESET", connection.Commands[0].CommandText);
        Assert.Contains(connection.Commands, command => string.Equals(command.CommandText, "USE DATABASE \"DB\"", StringComparison.Ordinal));
    }

    [Fact]
    public async Task UpdateAsync_RejectsAssigningKeyColumn()
    {
        FakeConnection connection = CreateConnection();
        SnowflakeSession session = CreateSession(connection);
        SnowflakeUpdateValues update = new SnowflakeUpdateValues(new[] { "ID" }, new object?[] { 1L });

        await Assert.ThrowsAsync<ArgumentException>(() => SnowflakeDml.UpdateAsync(
            session,
            "T",
            update,
            "ID",
            1L,
            new SnowflakeCommandOptions(30, 60),
            CancellationToken.None));
        Assert.DoesNotContain(connection.Commands, command => command.CommandText.StartsWith(AaDuplicateLiteral3, StringComparison.Ordinal));
    }

    private static FakeConnection CreateConnection(
        string account = "ACCT",
        string database = "DB",
        string schema = "SCH",
        string role = "ROLE",
        string warehouse = "WH")
    {
        return new FakeConnection(account, database, schema, role, warehouse);
    }

    private static SnowflakeMergeRequest<Row> CreateMergeRequest(
        IReadOnlyList<IReadOnlyList<Row>>? batches = null,
        SnowflakeTableCapabilities? capabilities = null,
        bool auditTargetUniqueness = false)
    {
        IReadOnlyList<IReadOnlyList<Row>> effectiveBatches;
        if (batches == null)
        {
            effectiveBatches = new List<IReadOnlyList<Row>>
            {
                new List<Row>
                {
                    new Row(1, "a"),
                    new Row(2, "b")
                }
            };
        }
        else
        {
            effectiveBatches = batches;
        }

        SnowflakeTableCapabilities? resolvedCapabilities = capabilities;
        if (resolvedCapabilities == null)
        {
            resolvedCapabilities = new SnowflakeTableCapabilities(SnowflakeTableKind.Hybrid);
        }

        SnowflakeTableCapabilities effectiveCapabilities = resolvedCapabilities;

        return new SnowflakeMergeRequest<Row>
        {
            TargetTable = "DB.SCH.TARGET",
            KeyColumn = "ID",
            SourceColumns = new[] { "ID", "NAME" },
            SourceBatches = effectiveBatches,
            KeySelector = row => row.Id.ToString(CultureInfo.InvariantCulture),
            Values = row => new object?[] { row.Id, row.Name },
            Capabilities = effectiveCapabilities,
            CommandOptions = new SnowflakeCommandOptions(30, 60),
            AuditTargetUniqueness = auditTargetUniqueness
        };
    }

    private static SnowflakeSession CreateSession(
        FakeConnection connection,
        int commandTimeoutSeconds = 30,
        int statementTimeoutSeconds = 60)
    {
        SnowflakeSessionContext context = new SnowflakeSessionContext(
            connection.Account,
            connection.Database,
            connection.Schema,
            connection.Role,
            connection.Warehouse);
        SnowflakeSessionOptions options = new SnowflakeSessionOptions(
            SnowflakeAuthMechanism.JsonWebToken,
            commandTimeoutSeconds,
            statementTimeoutSeconds);
        return new SnowflakeSession(connection, context, options);
    }

    private static FakeCommand FindCommand(FakeConnection connection, string prefix)
    {
        foreach (FakeCommand command in connection.Commands)
        {
            if (command.CommandText.StartsWith(prefix, StringComparison.Ordinal))
            {
                return command;
            }
        }

        throw new InvalidOperationException("No command found for prefix: " + prefix);
    }

    private static DbParameter FindParameter(FakeCommand command, string name)
    {
        foreach (DbParameter parameter in command.Parameters)
        {
            if (string.Equals(parameter.ParameterName, name, StringComparison.Ordinal))
            {
                return parameter;
            }
        }

        throw new InvalidOperationException("No parameter found for name: " + name);
    }


    private static FakeCommandResult Metadata(
        string account,
        string database,
        string schema,
        string role,
        string warehouse)
    {
        object?[][] row = new object[][]
        {
            new object[] { account, database, schema, role, warehouse }
        };
        return new FakeCommandResult(reader: new FakeDataReader(row), queryId: "meta");
    }

}

