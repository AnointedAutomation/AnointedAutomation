// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using AnointedAutomation.Logging.Buffers;
using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.PostgreSql
{
    /// <summary>
    /// Native PostgreSQL operations over a thread-safe <see cref="NpgsqlDataSource"/> pool. Every operation opens its own
    /// connection from the pool, so helpers are safe to share and callers never own a connection.
    /// </summary>
    public class PostgreSqlHelper : BufferedLogSource, IPostgreSqlHelper, IAsyncDisposable
    {
        private static readonly ConcurrentQueue<LogMessage> pgLogs = new ConcurrentQueue<LogMessage>();

        private readonly NpgsqlDataSource _dataSource;
        private string? _schema;

        /// <summary>
        /// Creates a helper backed by a thread-safe data source/pool built from <paramref name="connectionString"/>.
        /// The connection string is validated here; a bad string throws without opening a connection.
        /// </summary>
        /// <param name="connectionString">The PostgreSQL connection string.</param>
        /// <exception cref="ArgumentNullException"><paramref name="connectionString"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="connectionString"/> is empty.</exception>
        public PostgreSqlHelper(string connectionString)
        {
            ArgumentNullException.ThrowIfNull(connectionString);
            if (connectionString.Length == 0)
            {
                throw new ArgumentException("The connection string must not be empty.", nameof(connectionString));
            }

            ConnectionString = connectionString;
            _dataSource = NpgsqlDataSource.Create(connectionString);
        }

        /// <summary>The connection string this helper was built from.</summary>
        public string ConnectionString { get; }

        /// <summary>The shared, thread-safe data source/pool this helper draws connections from.</summary>
        public NpgsqlDataSource DataSource => _dataSource;

        /// <summary>
        /// The default schema used to qualify unqualified table identifiers.
        /// Null leaves PostgreSQL's default (<c>public</c>) resolution in place.
        /// </summary>
        public string? Schema
        {
            get => _schema;
            set
            {
                if (value != null && value.Length == 0)
                {
                    throw new ArgumentException("The schema must not be empty.", nameof(value));
                }

                _schema = value;
            }
        }

        /// <summary>
        /// Event triggered when a log message is added.
        /// </summary>
        public static event EventHandler<LogMessageEventArgs>? LogAdded;

        /// <summary>
        /// Event triggered when logs are cleared.
        /// </summary>
        public static event EventHandler? LogCleared;

        /// <summary>Begins a transaction on its own connection with the given isolation level.</summary>
        /// <param name="isolationLevel">The isolation level; defaults to <see cref="IsolationLevel.ReadCommitted"/>.</param>
        /// <param name="cancellationToken">The token to cancel the begin.</param>
        /// <returns>A transaction whose connection is owned by the helper until commit or rollback.</returns>
        public async Task<IPostgreSqlTransaction> BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken cancellationToken = default)
        {
            NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                NpgsqlTransaction transaction = await connection.BeginTransactionAsync(isolationLevel, cancellationToken).ConfigureAwait(false);
                return new PostgreSqlTransaction(this, connection, transaction);
            }
            catch (Exception ex)
            {
                AddLog(LogMessage.Error($"PostgreSqlHelper.BeginTransactionAsync: could not begin transaction on {DescribeTarget(ConnectionString)}.", ex));
                await connection.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>Clears all PostgreSQL operation logs and triggers the <see cref="LogCleared"/> event.</summary>
        public static void ClearLogs()
        {
            pgLogs.Clear();
            LogCleared?.Invoke(null, EventArgs.Empty);
        }

        /// <summary>
        /// Releases the pooled data source and its connections.
        /// </summary>
        public ValueTask DisposeAsync()
        {
            return _dataSource.DisposeAsync();
        }

        /// <summary>Runs a parameterized non-query (INSERT/UPDATE/DELETE/DDL) on its own connection.</summary>
        /// <param name="sql">The parameterized SQL statement using <c>@name</c> placeholders.</param>
        /// <param name="parameters">The typed parameters, sent to the server never concatenated.</param>
        /// <param name="cancellationToken">The token to cancel the operation.</param>
        /// <returns>The number of rows affected.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="sql"/> or <paramref name="parameters"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="sql"/> is empty.</exception>
        public Task<int> ExecuteNonQueryAsync(string sql, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
        {
            return ExecuteNonQueryAsync(null, null, sql, parameters, cancellationToken);
        }

        /// <summary>Runs a parameterized scalar query on its own connection.</summary>
        public Task<T?> ExecuteScalarAsync<T>(string sql, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
        {
            return ExecuteScalarAsync<T>(null, null, sql, parameters, cancellationToken);
        }

        /// <summary>Gets all PostgreSQL operation logs.</summary>
        /// <returns>A list of all log messages.</returns>
        public static IList<LogMessage> GetLogs()
        {
            return pgLogs.ToArray();
        }

        /// <summary>Streams rows from a parameterized query on its own connection.</summary>
        public IAsyncEnumerable<T> QueryAsync<T>(string sql, Func<NpgsqlDataReader, T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
        {
            return QueryAsync<T>(null, null, sql, map, parameters, cancellationToken);
        }

        /// <summary>Streams rows, resolving column ordinals once before the row loop.</summary>
        public IAsyncEnumerable<T> QueryAsync<T>(string sql, IReadOnlyList<string> columns, Func<NpgsqlDataReader, int[], T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
        {
            return QueryAsync<T>(null, null, sql, columns, map, parameters, cancellationToken);
        }

        /// <summary>Returns the first row of a parameterized query on its own connection, or default.</summary>
        public async Task<T?> QueryFirstOrDefaultAsync<T>(string sql, Func<NpgsqlDataReader, T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
        {
            await using IAsyncEnumerator<T> enumerator = QueryAsync<T>(null, null, sql, map, parameters, cancellationToken).GetAsyncEnumerator(cancellationToken);
            if (await enumerator.MoveNextAsync().ConfigureAwait(false))
            {
                return enumerator.Current;
            }

            return default;
        }

        /// <summary>Returns the first row, resolving column ordinals once before the row loop, or default.</summary>
        public async Task<T?> QueryFirstOrDefaultAsync<T>(string sql, IReadOnlyList<string> columns, Func<NpgsqlDataReader, int[], T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
        {
            await using IAsyncEnumerator<T> enumerator = QueryAsync<T>(null, null, sql, columns, map, parameters, cancellationToken).GetAsyncEnumerator(cancellationToken);
            if (await enumerator.MoveNextAsync().ConfigureAwait(false))
            {
                return enumerator.Current;
            }

            return default;
        }

        /// <summary>
        /// Quotes one identifier segment so it is case-sensitive and reserved-word safe. Doubles embedded double quotes.
        /// </summary>
        /// <param name="segment">One identifier segment (table, column, schema), never a whole SQL statement.</param>
        /// <returns>The doubly-quoted identifier.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="segment"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="segment"/> is empty.</exception>
        public string QuoteIdentifier(string segment)
        {
            ArgumentNullException.ThrowIfNull(segment);
            if (segment.Length == 0)
            {
                throw new ArgumentException("The identifier segment must not be empty.", nameof(segment));
            }

            return "\"" + segment.Replace("\"", "\"\"") + "\"";
        }

        /// <summary>Opens a connection and runs <c>SELECT 1</c>; true when the server is reachable.</summary>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        public async Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                await using NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
                using NpgsqlCommand command = connection.CreateCommand();
                command.CommandText = "SELECT 1";
                object? result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                bool connected = result != null;
                if (connected)
                {
                    AddLog(LogMessage.Info("Successfully connected to PostgreSQL database", ("target", DescribeTarget(ConnectionString))));
                }

                return connected;
            }
            catch (Exception ex) when (!IsFatal(ex))
            {
                AddLog(LogMessage.Error($"PostgreSqlHelper.TestConnection: could not connect to {DescribeTarget(ConnectionString)}", ex));
                return false;
            }
        }

        /// <summary>
        /// Adds a log message to the PostgreSQL operation logs.
        /// </summary>
        protected static void AddLog(LogMessage logMessage)
        {
            AppendLog(pgLogs, logMessage);
            LogAdded?.Invoke(null, new LogMessageEventArgs(logMessage));
        }

        /// <summary>
        /// "database 'x' on host 'y:port'" for log lines, read from a connection string WITHOUT the user or password.
        /// Never throws.
        /// </summary>
        /// <param name="connectionString">The connection string, or null.</param>
        /// <returns>The description.</returns>
        internal static string DescribeTarget(string? connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return "(no connection string)";
            }

            try
            {
                DbConnectionStringBuilder builder = new DbConnectionStringBuilder { ConnectionString = connectionString };
                string? database = builder.TryGetValue("Database", out object? db) ? Convert.ToString(db, CultureInfo.InvariantCulture) : "(unset)";
                string? host = builder.TryGetValue("Host", out object? h) ? Convert.ToString(h, CultureInfo.InvariantCulture) : "(unset)";
                string port = builder.TryGetValue("Port", out object? prt) ? ":" + Convert.ToString(prt, CultureInfo.InvariantCulture) : string.Empty;
                return $"database '{database}' on host '{host}{port}'";
            }
            catch (ArgumentException ex)
            {
                AddLog(LogMessage.Warning("PostgreSqlHelper.DescribeTarget: the connection string could not be parsed.", ex));
                return "(unparseable connection string)";
            }
        }

        /// <summary>Runs a parameterized non-query within an existing transaction.</summary>
        internal Task<int> ExecuteNonQueryAsync(NpgsqlConnection? connection, NpgsqlTransaction? transaction, string sql, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(sql);
            if (sql.Length == 0)
            {
                throw new ArgumentException("The SQL statement must not be empty.", nameof(sql));
            }

            ArgumentNullException.ThrowIfNull(parameters);
            return RunNonQueryAsync(connection, transaction, sql, parameters, cancellationToken);
        }

        /// <summary>Runs a parameterized scalar query within an existing transaction.</summary>
        internal async Task<T?> ExecuteScalarAsync<T>(NpgsqlConnection? connection, NpgsqlTransaction? transaction, string sql, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(sql);
            if (sql.Length == 0)
            {
                throw new ArgumentException("The SQL statement must not be empty.", nameof(sql));
            }

            ArgumentNullException.ThrowIfNull(parameters);
            bool ownsConnection = connection == null;
            NpgsqlConnection usedConnection;
            if (connection == null)
            {
                usedConnection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            }
            else
            {
                usedConnection = connection;
            }

            try
            {
                await using NpgsqlCommand command = CreateCommand(usedConnection, transaction, sql, parameters);
                cancellationToken.ThrowIfCancellationRequested();
                object? result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                return result == null || result == DBNull.Value ? default : (T)result;
            }
            finally
            {
                if (ownsConnection)
                {
                    await usedConnection.DisposeAsync().ConfigureAwait(false);
                }
            }
        }

        /// <summary>Streams rows from a parameterized query within an existing transaction.</summary>
        internal IAsyncEnumerable<T> QueryAsync<T>(NpgsqlConnection? connection, NpgsqlTransaction? transaction, string sql, Func<NpgsqlDataReader, T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(sql);
            if (sql.Length == 0)
            {
                throw new ArgumentException("The SQL statement must not be empty.", nameof(sql));
            }

            ArgumentNullException.ThrowIfNull(map);
            ArgumentNullException.ThrowIfNull(parameters);
            return ReadRowsAsync(_dataSource, connection, transaction, sql, map, parameters, cancellationToken);
        }

        /// <summary>Streams rows within an existing transaction, resolving column ordinals once before the row loop.</summary>
        internal IAsyncEnumerable<T> QueryAsync<T>(NpgsqlConnection? connection, NpgsqlTransaction? transaction, string sql, IReadOnlyList<string> columns, Func<NpgsqlDataReader, int[], T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
        {
            return ReadRowsAsync<T>(_dataSource, connection, transaction, sql, columns, map, parameters, cancellationToken);
        }

        /// <summary>Returns the first row of a parameterized query within an existing transaction, or default.</summary>
        internal async Task<T?> QueryFirstOrDefaultAsync<T>(NpgsqlConnection? connection, NpgsqlTransaction? transaction, string sql, Func<NpgsqlDataReader, T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
        {
            await using IAsyncEnumerator<T> enumerator = QueryAsync<T>(connection, transaction, sql, map, parameters, cancellationToken).GetAsyncEnumerator(cancellationToken);
            if (await enumerator.MoveNextAsync().ConfigureAwait(false))
            {
                return enumerator.Current;
            }

            return default;
        }

        /// <summary>Returns the first row within an existing transaction, resolving column ordinals once before the row loop, or default.</summary>
        internal async Task<T?> QueryFirstOrDefaultAsync<T>(NpgsqlConnection? connection, NpgsqlTransaction? transaction, string sql, IReadOnlyList<string> columns, Func<NpgsqlDataReader, int[], T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
        {
            await using IAsyncEnumerator<T> enumerator = QueryAsync<T>(connection, transaction, sql, columns, map, parameters, cancellationToken).GetAsyncEnumerator(cancellationToken);
            if (await enumerator.MoveNextAsync().ConfigureAwait(false))
            {
                return enumerator.Current;
            }

            return default;
        }

        private static void AddParameters(NpgsqlCommand command, IEnumerable<PgParameter> parameters)
        {
            foreach (PgParameter parameter in parameters)
            {
                command.Parameters.Add(CreateParameter(command, parameter));
            }
        }

        private static NpgsqlCommand CreateCommand(NpgsqlConnection connection, NpgsqlTransaction? transaction, string sql, IEnumerable<PgParameter> parameters)
        {
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.CommandTimeout = connection.CommandTimeout;
            if (transaction != null)
            {
                command.Transaction = transaction;
            }

            AddParameters(command, parameters);
            return command;
        }


        private static NpgsqlParameter CreateParameter(NpgsqlCommand command, PgParameter parameter)
        {
            NpgsqlParameter input = command.CreateParameter();
            input.ParameterName = NormalizeParameterName(parameter.Name);
            input.Direction = ParameterDirection.Input;
            input.NpgsqlDbType = parameter.DbType;
            input.Value = NormalizeParameterValue(parameter.Value, parameter.DbType);
            if (parameter.Size.HasValue)
            {
                input.Size = parameter.Size.Value;
            }

            if (parameter.Precision.HasValue)
            {
                input.Precision = parameter.Precision.Value;
            }

            if (parameter.Scale.HasValue)
            {
                input.Scale = parameter.Scale.Value;
            }

            return input;
        }

        private static bool IsFatal(Exception ex)
        {
            return ex.GetType() == typeof(OutOfMemoryException)
                || ex.GetType() == typeof(StackOverflowException);
        }

        private static object? NormalizeDateTime(DateTime value, NpgsqlDbType dbType)
        {
            if (dbType == NpgsqlDbType.TimestampTz)
            {
                return NormalizeDateTimeForTimestampTz(value);
            }

            if (dbType == NpgsqlDbType.Timestamp)
            {
                return NormalizeDateTimeForTimestamp(value);
            }

            return null;
        }

        private static DateTime NormalizeDateTimeForTimestamp(DateTime value)
        {
            if (value.Kind == DateTimeKind.Unspecified)
            {
                return value;
            }

            return DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
        }

        private static DateTime NormalizeDateTimeForTimestampTz(DateTime value)
        {
            if (value.Kind == DateTimeKind.Unspecified)
            {
                return DateTime.SpecifyKind(value, DateTimeKind.Utc);
            }

            if (value.Kind == DateTimeKind.Local)
            {
                return value.ToUniversalTime();
            }

            return value;
        }

        private static object NormalizeJsonbValue(object value)
        {
            if (value is byte[] || value is System.Text.Json.JsonDocument || value is System.Text.Json.JsonElement)
            {
                return value;
            }

            string json;
            if (value is string text)
            {
                json = System.Text.Json.JsonSerializer.Serialize(text);
            }
            else
            {
                json = System.Text.Json.JsonSerializer.Serialize(value);
            }

            return System.Text.Json.JsonDocument.Parse(json);
        }

        private static string NormalizeParameterName(string name)
        {
            string normalized = name.StartsWith("@", StringComparison.Ordinal) ? name.Substring(1) : name;
            if (string.IsNullOrWhiteSpace(normalized))
            {
                throw new ArgumentException("The parameter name must not be empty.", nameof(name));
            }

            return normalized;
        }

        private static object NormalizeParameterValue(object? value, NpgsqlDbType dbType)
        {
            if (value == null)
            {
                return DBNull.Value;
            }

            object? normalized = NormalizeTemporalValue(value, dbType);
            if (normalized != null)
            {
                return normalized;
            }

            object? unsigned = TryNormalizeUnsigned(value, dbType);
            if (unsigned != null)
            {
                return unsigned;
            }

            object? array = TryNormalizeArray(value, dbType);
            if (array != null)
            {
                return array;
            }

            if (value.GetType().IsEnum)
            {
                object? converted = Convert.ChangeType(value, Enum.GetUnderlyingType(value.GetType()), CultureInfo.InvariantCulture);
                if (converted == null)
                {
                    return DBNull.Value;
                }

                return converted;
            }

            if (dbType == NpgsqlDbType.Jsonb)
            {
                return NormalizeJsonbValue(value);
            }

            return value;
        }

        private static object? NormalizeTemporalValue(object value, NpgsqlDbType dbType)
        {
            if (value is DateTime dateTime)
            {
                return NormalizeDateTime(dateTime, dbType);
            }

            if (value is DateTimeOffset dateTimeOffset && dbType == NpgsqlDbType.TimestampTz)
            {
                return dateTimeOffset.ToUniversalTime();
            }

            return null;
        }

        private static async IAsyncEnumerable<T> ReadRowsAsync<T>(
            NpgsqlDataSource dataSource, NpgsqlConnection? connection, NpgsqlTransaction? transaction, string sql,
            Func<NpgsqlDataReader, T> map, IEnumerable<PgParameter> parameters, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (T item in ReadRowsAsync<T>(dataSource, connection, transaction, sql, null, (reader, _) => map(reader), parameters, cancellationToken).ConfigureAwait(false))
            {
                yield return item;
            }
        }

        private static async IAsyncEnumerable<T> ReadRowsAsync<T>(
            NpgsqlDataSource dataSource, NpgsqlConnection? connection, NpgsqlTransaction? transaction, string sql,
            IReadOnlyList<string>? columns, Func<NpgsqlDataReader, int[], T> map, IEnumerable<PgParameter> parameters, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            bool ownsConnection = connection == null;
            NpgsqlConnection usedConnection;
            if (connection == null)
            {
                usedConnection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            }
            else
            {
                usedConnection = connection;
            }

            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                await using NpgsqlCommand command = usedConnection.CreateCommand();
                command.CommandText = sql;
                command.CommandTimeout = usedConnection.CommandTimeout;
                if (transaction != null)
                {
                    command.Transaction = transaction;
                }

                AddParameters(command, parameters);
                await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(
                    CommandBehavior.SequentialAccess | CommandBehavior.SingleResult, cancellationToken).ConfigureAwait(false);

                int[] ordinals = Array.Empty<int>();
                if (columns != null)
                {
                    ordinals = new int[columns.Count];
                    for (int i = 0; i < columns.Count; i++)
                    {
                        ordinals[i] = reader.GetOrdinal(columns[i]);
                    }
                }

                for (; ; )
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        yield break;
                    }

                    cancellationToken.ThrowIfCancellationRequested();
                    yield return map(reader, ordinals);
                }
            }
            finally
            {
                if (ownsConnection)
                {
                    await usedConnection.DisposeAsync().ConfigureAwait(false);
                }
            }
        }

        private async Task<int> RunNonQueryAsync(NpgsqlConnection? connection, NpgsqlTransaction? transaction, string sql, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken)
        {
            bool ownsConnection = connection == null;
            NpgsqlConnection usedConnection;
            if (connection == null)
            {
                usedConnection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            }
            else
            {
                usedConnection = connection;
            }

            try
            {
                await using NpgsqlCommand command = CreateCommand(usedConnection, transaction, sql, parameters);
                cancellationToken.ThrowIfCancellationRequested();
                int affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                return affected;
            }
            finally
            {
                if (ownsConnection)
                {
                    await usedConnection.DisposeAsync().ConfigureAwait(false);
                }
            }
        }

        private static object? TryNormalizeArray(object value, NpgsqlDbType dbType)
        {
            if (value is not Array array)
            {
                return null;
            }

            int arrayFlag = (int)NpgsqlDbType.Array;
            if (((int)dbType & arrayFlag) == 0)
            {
                return null;
            }

            if (array.GetType().GetElementType() != typeof(DateTime))
            {
                return null;
            }

            NpgsqlDbType elementDbType = (NpgsqlDbType)((int)dbType - arrayFlag);
            DateTime[] converted = new DateTime[array.Length];
            for (int i = 0; i < array.Length; i++)
            {
                object? element = array.GetValue(i);
                if (element is DateTime dateTime)
                {
                    object? elementNormalized = NormalizeDateTime(dateTime, elementDbType);
                    converted[i] = elementNormalized is DateTime normalizedDateTime ? normalizedDateTime : dateTime;
                }
                else
                {
                    converted[i] = default;
                }
            }

            return converted;
        }

        private static object? TryNormalizeUnsigned(object value, NpgsqlDbType dbType)
        {
            Type valueType = value.GetType();
            if (valueType == typeof(uint) && dbType == NpgsqlDbType.Bigint)
            {
                return Convert.ToInt64(value, CultureInfo.InvariantCulture);
            }

            if (valueType == typeof(ushort) && dbType == NpgsqlDbType.Integer)
            {
                return Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }

            if (valueType == typeof(ulong) && dbType == NpgsqlDbType.Numeric)
            {
                return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            }

            return null;
        }

        private sealed class PostgreSqlTransaction : IPostgreSqlTransaction
        {
            private readonly NpgsqlConnection _connection;
            private readonly PostgreSqlHelper _helper;
            private readonly NpgsqlTransaction _transaction;
            private bool _completed;

            public PostgreSqlTransaction(PostgreSqlHelper helper, NpgsqlConnection connection, NpgsqlTransaction transaction)
            {
                _helper = helper;
                _connection = connection;
                _transaction = transaction;
            }

            public NpgsqlConnection Connection => _connection;

            public async Task CommitAsync(CancellationToken cancellationToken = default)
            {
                if (_completed)
                {
                    throw new InvalidOperationException("The transaction has already been completed.");
                }

                try
                {
                    await _transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                    _completed = true;
                }
                catch (OperationCanceledException)
                {
                    _completed = true;
                    throw;
                }
                catch (Exception ex)
                {
                    _completed = true;
                    AddLog(LogMessage.Error($"PostgreSqlTransaction.CommitAsync: commit failed for {DescribeTarget(_helper.ConnectionString)}.", ex));
                    throw;
                }
                finally
                {
                    await _transaction.DisposeAsync().ConfigureAwait(false);
                    await _connection.DisposeAsync().ConfigureAwait(false);
                }
            }

            public async ValueTask DisposeAsync()
            {
                if (_completed)
                {
                    return;
                }

                _completed = true;
                try
                {
                    await _transaction.RollbackAsync().ConfigureAwait(false);
                }
                catch (Exception ex) when (!IsFatal(ex))
                {
                    AddLog(LogMessage.Warning("PostgreSqlTransaction.DisposeAsync: rollback during dispose failed.", ex));
                }
                finally
                {
                    await _transaction.DisposeAsync().ConfigureAwait(false);
                    await _connection.DisposeAsync().ConfigureAwait(false);
                }
            }
            public Task<int> ExecuteNonQueryAsync(string sql, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
            {
                return _helper.ExecuteNonQueryAsync(_connection, _transaction, sql, parameters, cancellationToken);
            }

            public Task<T?> ExecuteScalarAsync<T>(string sql, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
            {
                return _helper.ExecuteScalarAsync<T>(_connection, _transaction, sql, parameters, cancellationToken);
            }

            public IAsyncEnumerable<T> QueryAsync<T>(string sql, Func<NpgsqlDataReader, T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
            {
                return _helper.QueryAsync<T>(_connection, _transaction, sql, map, parameters, cancellationToken);
            }

            public Task<T?> QueryFirstOrDefaultAsync<T>(string sql, Func<NpgsqlDataReader, T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default)
            {
                return _helper.QueryFirstOrDefaultAsync(_connection, _transaction, sql, map, parameters, cancellationToken);
            }

            public async Task RollbackAsync(CancellationToken cancellationToken = default)
            {
                if (_completed)
                {
                    return;
                }

                _completed = true;
                try
                {
                    await _transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                }
                finally
                {
                    await _transaction.DisposeAsync().ConfigureAwait(false);
                    await _connection.DisposeAsync().ConfigureAwait(false);
                }
            }



            public Task RollbackToSavepointAsync(string name, CancellationToken cancellationToken = default)
            {
                ArgumentNullException.ThrowIfNull(name);
                if (name.Length == 0)
                {
                    throw new ArgumentException("The savepoint name must not be empty.", nameof(name));
                }

                return ExecuteSavepointSql(_connection, _transaction, $"ROLLBACK TO SAVEPOINT {_helper.QuoteIdentifier(name)}", cancellationToken);
            }

            public Task SavepointAsync(string name, CancellationToken cancellationToken = default)
            {
                ArgumentNullException.ThrowIfNull(name);
                if (name.Length == 0)
                {
                    throw new ArgumentException("The savepoint name must not be empty.", nameof(name));
                }

                return ExecuteSavepointSql(_connection, _transaction, $"SAVEPOINT {_helper.QuoteIdentifier(name)}", cancellationToken);
            }

            /// <summary>
            /// Runs <c>SAVEPOINT</c> / <c>ROLLBACK TO SAVEPOINT</c> on a connection within a transaction.
            /// </summary>
            private static async Task ExecuteSavepointSql(NpgsqlConnection connection, NpgsqlTransaction transaction, string sql, CancellationToken cancellationToken)
            {
                await using NpgsqlCommand command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = sql;
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
