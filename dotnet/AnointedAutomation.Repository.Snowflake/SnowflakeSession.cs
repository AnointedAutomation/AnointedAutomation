// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Scoped Snowflake session with reset, bounded queries, explicit DML and guarded MERGE.</summary>
public sealed class SnowflakeSession
{
    /// <summary>Creates a session for an open, caller-owned connection.</summary>
    /// <param name="connection">Open connection; the caller owns and disposes it.</param>
    /// <param name="context">Scoped account/database/schema/role/warehouse context.</param>
    /// <param name="options">Session defaults and explicit authentication mechanism.</param>
    public SnowflakeSession(
        DbConnection connection,
        SnowflakeSessionContext context,
        SnowflakeSessionOptions options)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(options);
        if (connection.State != ConnectionState.Open)
        {
            throw new InvalidOperationException("The connection must be open before creating a session.");
        }

        Connection = connection;
        Context = context;
        Options = options;
    }

    /// <summary>Caller-owned connection used by the session.</summary>
    public DbConnection Connection { get; }

    /// <summary>Scoped session context.</summary>
    public SnowflakeSessionContext Context { get; }

    /// <summary>Session defaults and authentication mechanism.</summary>
    public SnowflakeSessionOptions Options { get; }

    /// <summary>Detects the target table kind from Snowflake metadata.</summary>
    /// <param name="table">Unqualified table name in the session schema.</param>
    /// <param name="cancellationToken">Cancels the metadata query.</param>
    /// <returns>Capabilities proven by metadata.</returns>
    public Task<SnowflakeTableCapabilities> DetectTableCapabilitiesAsync(
        string table,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(table);
        if (table.Contains('.'))
        {
            throw new ArgumentException(
                "Pass an unqualified table name; the session supplies the database and schema.",
                nameof(table));
        }

        return SnowflakeTableCapabilities.DetectAsync(
            Connection,
            Context.Schema,
            table,
            cancellationToken);
    }

    /// <summary>Executes a DML statement and returns rows affected.</summary>
    /// <param name="sql">Explicit statement text.</param>
    /// <param name="parameters">Typed parameters.</param>
    /// <param name="options">Optional per-command options.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>Rows affected.</returns>
    /// <exception cref="SnowflakeQueryException">The statement failed.</exception>
    public async Task<int> ExecuteNonQueryAsync(
        string sql,
        IEnumerable<SnowflakeParameter> parameters,
        SnowflakeCommandOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        SnowflakeExecutionResult result = await ExecuteWithResultAsync(
            sql,
            parameters,
            options,
            cancellationToken).ConfigureAwait(false);
        return result.ThrowIfFailed().RowsAffected;
    }

    /// <summary>Executes a scalar query and converts the single value to <typeparamref name="T"/>.</summary>
    /// <typeparam name="T">Target type.</typeparam>
    /// <param name="sql">Explicit SELECT returning one row and one column.</param>
    /// <param name="parameters">Typed parameters.</param>
    /// <param name="options">Optional per-command options.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>The scalar value; null when T is nullable and the column is null.</returns>
    /// <exception cref="InvalidOperationException">The query did not return exactly one row.</exception>
    public async Task<T?> ExecuteScalarAsync<T>(
        string sql,
        IEnumerable<SnowflakeParameter> parameters,
        SnowflakeCommandOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        IReadOnlyList<SnowflakeParameter> bound = Bind(parameters);
        SnowflakeCommandOptions effective = ResolveOptions(options, Options);
        await ApplySessionSettingsAsync(effective, cancellationToken).ConfigureAwait(false);
        await using DbCommand command = CreateCommand(sql, bound, effective);
        await using DbDataReader reader = await command
            .ExecuteReaderAsync(CommandBehavior.SingleResult, cancellationToken)
            .ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException("The scalar query returned no row.");
        }

        object? value = reader.GetValue(0);
        if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException("The scalar query returned more than one row.");
        }

        return SnowflakeValueConverter.Convert<T>(value);
    }

    /// <summary>Executes a DML/DDL statement and returns its outcome, query ID and redacted error.</summary>
    /// <param name="sql">Explicit statement text.</param>
    /// <param name="parameters">Typed parameters; no text interpolation.</param>
    /// <param name="options">Optional per-command options.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>Execution outcome, query ID and error accounting.</returns>
    public async Task<SnowflakeExecutionResult> ExecuteWithResultAsync(
        string sql,
        IEnumerable<SnowflakeParameter> parameters,
        SnowflakeCommandOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteWithResultAsync(
            sql,
            parameters,
            options,
            cancellationToken,
            "SnowflakeSession.ExecuteWithResultAsync").ConfigureAwait(false);
    }

    /// <summary>Returns the current session metadata.</summary>
    /// <param name="cancellationToken">Cancels the metadata query.</param>
    /// <returns>Current account, database, schema, role and warehouse.</returns>
    public async Task<SnowflakeSessionInfo> GetSessionInfoAsync(CancellationToken cancellationToken = default)
    {
        await ApplySessionSettingsAsync(Options, cancellationToken).ConfigureAwait(false);
        return await ReadSessionInfoAsync(Options, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Applies the scoped context, statement timeout and job metadata.</summary>
    /// <param name="cancellationToken">Cancels the reset and initialization statements.</param>
    /// <exception cref="SnowflakeQueryException">A session statement failed.</exception>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await ApplySessionSettingsAsync(Options, cancellationToken).ConfigureAwait(false);
        await UseAsync("USE DATABASE " + SnowflakeIdentifier.Quote(Context.Database), cancellationToken).ConfigureAwait(false);
        await UseAsync("USE SCHEMA " + SnowflakeIdentifier.Quote(Context.Schema), cancellationToken).ConfigureAwait(false);
        await UseAsync("USE ROLE " + SnowflakeIdentifier.Quote(Context.Role), cancellationToken).ConfigureAwait(false);
        await UseAsync("USE WAREHOUSE " + SnowflakeIdentifier.Quote(Context.Warehouse), cancellationToken).ConfigureAwait(false);

        SnowflakeSessionInfo info = await ReadSessionInfoAsync(Options, cancellationToken).ConfigureAwait(false);
        if (!string.Equals(info.Account, Context.Account, StringComparison.Ordinal)
            || !string.Equals(info.Database, Context.Database, StringComparison.Ordinal)
            || !string.Equals(info.Schema, Context.Schema, StringComparison.Ordinal)
            || !string.Equals(info.Role, Context.Role, StringComparison.Ordinal)
            || !string.Equals(info.Warehouse, Context.Warehouse, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The connection is not scoped to the requested account/database/schema/role/warehouse.");
        }
    }

    /// <summary>Executes a keyset page on a declared stable ordering.</summary>
    /// <typeparam name="T">Row type produced by the mapper.</typeparam>
    /// <param name="request">Keyset request; the SQL must not contain WHERE, ORDER BY or LIMIT.</param>
    /// <param name="map">Row mapper.</param>
    /// <param name="cancellationToken">Cancels the command and reads.</param>
    /// <returns>At most the requested page size.</returns>
    public async Task<IReadOnlyList<T>> KeysetQueryAsync<T>(
        SnowflakeKeysetRequest request,
        Func<DbDataReader, T> map,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(map);
        string sql = request.Sql.TrimEnd();
        if (request.After != null)
        {
            sql += " WHERE " + SnowflakeIdentifier.Quote(request.KeysetColumn) + " > @snowflake_keyset_cursor";
        }

        sql += " ORDER BY " + request.OrderBy + " LIMIT @snowflake_max_rows";
        List<SnowflakeParameter> parameters = new List<SnowflakeParameter>(Bind(request.Parameters));
        if (request.After != null)
        {
            parameters.Add(SnowflakeParameter.FromValue("@snowflake_keyset_cursor", request.After));
        }

        parameters.Add(SnowflakeParameter.FromValue("@snowflake_max_rows", request.MaxRows, SnowflakeType.Int64));
        return await QueryAsync<T>(sql, parameters, request.MaxRows, map, request.Options, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Runs one guarded MERGE after cross-batch source and target uniqueness checks.</summary>
    /// <typeparam name="T">Source row type.</typeparam>
    /// <param name="request">Merge request.</param>
    /// <param name="cancellationToken">Cancels validation and the MERGE.</param>
    /// <returns>Merge result with the execution outcome and query ID.</returns>
    public Task<SnowflakeMergeResult> MergeAsync<T>(
        SnowflakeMergeRequest<T> request,
        CancellationToken cancellationToken = default)
    {
        return new SnowflakeMergeExecutor<T>(
            this,
            (mergeRequest, mergeSql, parameters, token) => ExecuteMergeAsync<T>(
                mergeRequest,
                mergeSql,
                parameters,
                token)).MergeAsync(request, cancellationToken);
    }

    /// <summary>Materializes a bounded query.</summary>
    /// <typeparam name="T">Row type produced by the mapper.</typeparam>
    /// <param name="sql">Explicit SELECT.</param>
    /// <param name="parameters">Typed parameters.</param>
    /// <param name="maxRows">Maximum rows; must be positive.</param>
    /// <param name="map">Row mapper.</param>
    /// <param name="options">Optional per-command options.</param>
    /// <param name="cancellationToken">Cancels the command and reads.</param>
    /// <returns>At most maxRows rows.</returns>
    public async Task<IReadOnlyList<T>> QueryAsync<T>(
        string sql,
        IEnumerable<SnowflakeParameter> parameters,
        int maxRows,
        Func<DbDataReader, T> map,
        SnowflakeCommandOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        ArgumentNullException.ThrowIfNull(map);
        if (maxRows <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxRows));
        }

        IReadOnlyList<SnowflakeParameter> bound = Bind(parameters);
        SnowflakeCommandOptions effective = ResolveOptions(options, Options);
        await ApplySessionSettingsAsync(effective, cancellationToken).ConfigureAwait(false);
        await using DbCommand command = CreateCommand(sql, bound, effective);
        await using DbDataReader reader = await command
            .ExecuteReaderAsync(CommandBehavior.SequentialAccess | CommandBehavior.SingleResult, cancellationToken)
            .ConfigureAwait(false);
        List<T> rows = new List<T>(maxRows);
        for (int index = 0; index < maxRows; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                break;
            }

            rows.Add(map(reader));
        }

        return rows;
    }

    /// <summary>Resets the session and reapplies the scoped context.</summary>
    /// <param name="cancellationToken">Cancels the reset and reapplication.</param>
    /// <exception cref="SnowflakeQueryException">The reset or initialization failed.</exception>
    public async Task ResetAsync(CancellationToken cancellationToken = default)
    {
        SnowflakeExecutionResult reset = await ExecuteNonQueryCoreAsync(
            "RESET",
            Array.Empty<SnowflakeParameter>(),
            Options,
            cancellationToken).ConfigureAwait(false);
        reset.ThrowIfFailed();
        await InitializeAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Streams a bounded query and disposes the reader and command on exit or failure.</summary>
    /// <typeparam name="T">Row type produced by the mapper.</typeparam>
    /// <param name="sql">Explicit SELECT.</param>
    /// <param name="parameters">Typed parameters.</param>
    /// <param name="maxRows">Maximum rows; must be positive.</param>
    /// <param name="map">Row mapper.</param>
    /// <param name="options">Optional per-command options.</param>
    /// <param name="cancellationToken">Cancels the command and reads.</param>
    /// <returns>An asynchronous sequence of at most maxRows rows.</returns>
    public IAsyncEnumerable<T> StreamAsync<T>(
        string sql,
        IEnumerable<SnowflakeParameter> parameters,
        int maxRows,
        Func<DbDataReader, T> map,
        SnowflakeCommandOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        ArgumentNullException.ThrowIfNull(map);
        if (maxRows <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxRows));
        }

        return StreamCoreAsync<T>(sql, parameters, maxRows, map, options, cancellationToken);
    }

    private async Task ApplySessionSettingsAsync(SnowflakeCommandOptions options, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        string timeout = options.StatementTimeoutSeconds.ToString(CultureInfo.InvariantCulture);
        SnowflakeExecutionResult timeoutResult = await ExecuteNonQueryCoreAsync(
            "ALTER SESSION SET STATEMENT_TIMEOUT_IN_SECONDS = " + timeout,
            Array.Empty<SnowflakeParameter>(),
            options,
            cancellationToken).ConfigureAwait(false);
        timeoutResult.ThrowIfFailed();

        if (options.Application != null)
        {
            SnowflakeExecutionResult applicationResult = await ExecuteNonQueryCoreAsync(
                "ALTER SESSION SET APPLICATION_NAME = " + SnowflakeIdentifier.Literal(options.Application),
                Array.Empty<SnowflakeParameter>(),
                options,
                cancellationToken).ConfigureAwait(false);
            applicationResult.ThrowIfFailed();
        }

        string? queryTag = options.ResolvedQueryTag;
        if (queryTag != null)
        {
            SnowflakeExecutionResult tagResult = await ExecuteNonQueryCoreAsync(
                "ALTER SESSION SET QUERY_TAG = " + SnowflakeIdentifier.Literal(queryTag),
                Array.Empty<SnowflakeParameter>(),
                options,
                cancellationToken).ConfigureAwait(false);
            tagResult.ThrowIfFailed();
        }
    }

    private static IReadOnlyList<SnowflakeParameter> Bind(IEnumerable<SnowflakeParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        List<SnowflakeParameter> bound = new List<SnowflakeParameter>();
        foreach (SnowflakeParameter parameter in parameters)
        {
            if (parameter == null)
            {
                throw new ArgumentException("Parameters must not contain null.", nameof(parameters));
            }

            bound.Add(parameter);
        }

        return bound;
    }

    private static SnowflakeExecutionResult CancelledResult(
        DbCommand? command,
        bool submitted,
        OperationCanceledException exception,
        SnowflakeCommandOptions options,
        string operation)
    {
        string? queryId = QueryIdOf(command);
        SnowflakeQueryOutcome outcome = submitted
            ? SnowflakeQueryOutcome.PartialUnknown
            : SnowflakeQueryOutcome.NotSubmitted;
        string message = submitted
            ? "The command was canceled after submission; its outcome may be partial."
            : "The command was canceled before submission.";
        SnowflakeExecutionResult result = new SnowflakeExecutionResult(
            outcome,
            queryId,
            null,
            message,
            0,
            options.Tags);
        result.SourceException = exception;
        LogMessage.Warning(
            operation + ": operation canceled; " + message + " QueryId=" + queryId + ".",
            exception);
        return result;
    }

    private DbCommand CreateCommand(
        string sql,
        IReadOnlyList<SnowflakeParameter> parameters,
        SnowflakeCommandOptions options)
    {
        DbCommand command = Connection.CreateCommand();
        try
        {
            command.CommandText = sql;
            command.CommandTimeout = options.CommandTimeoutSeconds;
            foreach (SnowflakeParameter parameter in parameters)
            {
                DbParameter dbParameter = command.CreateParameter();
                parameter.ApplyTo(dbParameter);
                command.Parameters.Add(dbParameter);
            }

            return command;
        }
        catch (Exception exception)
        {
            LogMessage.Error("SnowflakeSession.CreateCommand: failed to prepare the command.", exception);
            command.Dispose();
            throw;
        }
    }

    private async Task<SnowflakeExecutionResult> ExecuteMergeAsync<T>(
        SnowflakeMergeRequest<T> request,
        string mergeSql,
        IReadOnlyList<SnowflakeParameter> parameters,
        CancellationToken cancellationToken)
    {
        return await ExecuteWithResultAsync(mergeSql, parameters, request.CommandOptions, cancellationToken, "SnowflakeSession.ExecuteMergeAsync")
            .ConfigureAwait(false);
    }

    private async Task<SnowflakeExecutionResult> ExecuteNonQueryCoreAsync(
        string sql,
        IReadOnlyList<SnowflakeParameter> parameters,
        SnowflakeCommandOptions options,
        CancellationToken cancellationToken,
        string operation = "ExecuteNonQueryCoreAsync")
    {
        bool submitted = false;
        DbCommand? command = null;
        try
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return NotSubmittedResult(options);
            }

            command = CreateCommand(sql, parameters, options);
            submitted = true;
            int rowsAffected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            string? queryId = QueryIdOf(command);
            return new SnowflakeExecutionResult(
                SnowflakeQueryOutcome.Succeeded,
                queryId,
                null,
                null,
                rowsAffected,
                options.Tags);
        }
        catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested)
        {
            return CancelledResult(command, submitted, exception, options, operation);
        }
        catch (DbException exception)
        {
            return FailedResult(command, exception, options, operation);
        }
        finally
        {
            if (command != null)
            {
                await command.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    private async Task<SnowflakeExecutionResult> ExecuteWithResultAsync(
        string sql,
        IEnumerable<SnowflakeParameter> parameters,
        SnowflakeCommandOptions? options,
        CancellationToken cancellationToken,
        string operation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        IReadOnlyList<SnowflakeParameter> bound = Bind(parameters);
        SnowflakeCommandOptions effective = ResolveOptions(options, Options);
        await ApplySessionSettingsAsync(effective, cancellationToken).ConfigureAwait(false);
        return await ExecuteNonQueryCoreAsync(sql, bound, effective, cancellationToken, operation).ConfigureAwait(false);
    }

    private static SnowflakeExecutionResult FailedResult(
        DbCommand? command,
        DbException exception,
        SnowflakeCommandOptions options,
        string operation)
    {
        string? queryId = QueryIdOf(command);
        string? errorCode = SnowflakeErrors.TryGetErrorCode(exception);
        SnowflakeQueryOutcome outcome = errorCode == null
            ? SnowflakeQueryOutcome.Unknown
            : SnowflakeQueryOutcome.KnownFailed;
        string message = SnowflakeErrors.Redact(exception.Message);
        SnowflakeExecutionResult result = new SnowflakeExecutionResult(
            outcome,
            queryId,
            errorCode,
            message,
            0,
            options.Tags);
        result.SourceException = exception;
        LogMessage.Error(
            operation + ": the command failed with "
            + errorCode + ". QueryId=" + queryId + ".",
            exception);
        return result;
    }

    private static SnowflakeExecutionResult NotSubmittedResult(SnowflakeCommandOptions options)
    {
        return new SnowflakeExecutionResult(
            SnowflakeQueryOutcome.NotSubmitted,
            errorMessage: "The command was canceled before submission.",
            tags: options.Tags);
    }

    private static string? QueryIdOf(DbCommand? command)
    {
        string? queryId = null;
        if (command != null)
        {
            SnowflakeCommandInfo.TryGetQueryId(command, out queryId);
        }

        return queryId;
    }

    private async Task<SnowflakeSessionInfo> ReadSessionInfoAsync(
        SnowflakeCommandOptions options,
        CancellationToken cancellationToken)
    {
        const string sql = "SELECT CURRENT_ACCOUNT(), CURRENT_DATABASE(), CURRENT_SCHEMA(), CURRENT_ROLE(), CURRENT_WAREHOUSE()";
        await using DbCommand command = CreateCommand(sql, Array.Empty<SnowflakeParameter>(), options);
        await using DbDataReader reader = await command
            .ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken)
            .ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException("The session metadata query returned no row.");
        }

        string account = reader.GetString(0);
        string database = reader.GetString(1);
        string schema = reader.GetString(2);
        string role = reader.GetString(3);
        string warehouse = reader.GetString(4);
        return new SnowflakeSessionInfo(account, database, schema, role, warehouse);
    }

    private static SnowflakeCommandOptions ResolveOptions(
        SnowflakeCommandOptions? options,
        SnowflakeSessionOptions defaults)
    {
        if (options == null)
        {
            return defaults;
        }

        return options;
    }

    private async IAsyncEnumerable<T> StreamCoreAsync<T>(
        string sql,
        IEnumerable<SnowflakeParameter> parameters,
        int maxRows,
        Func<DbDataReader, T> map,
        SnowflakeCommandOptions? options,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        IReadOnlyList<SnowflakeParameter> bound = Bind(parameters);
        SnowflakeCommandOptions effective = ResolveOptions(options, Options);
        await ApplySessionSettingsAsync(effective, cancellationToken).ConfigureAwait(false);
        await using DbCommand command = CreateCommand(sql, bound, effective);
        await using DbDataReader reader = await command
            .ExecuteReaderAsync(CommandBehavior.SequentialAccess | CommandBehavior.SingleResult, cancellationToken)
            .ConfigureAwait(false);
        for (int index = 0; index < maxRows; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                yield break;
            }

            yield return map(reader);
        }
    }

    private async Task UseAsync(string sql, CancellationToken cancellationToken)
    {
        SnowflakeExecutionResult result = await ExecuteNonQueryCoreAsync(
            sql,
            Array.Empty<SnowflakeParameter>(),
            Options,
            cancellationToken).ConfigureAwait(false);
        result.ThrowIfFailed();
    }
}
// Jesus is King ✝️