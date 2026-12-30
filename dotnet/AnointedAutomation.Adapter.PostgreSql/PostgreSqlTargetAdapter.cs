// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Adapter.PostgreSql
{
    /// <summary>A PostgreSQL target adapter. Writes are parameterized and transaction-protected, identifiers are
    /// validated and quoted, and upsert uses PostgreSQL ON CONFLICT on the declared key column. No DDL is issued.</summary>
    public sealed class PostgreSqlTargetAdapter : ITargetAdapter
    {
        private const string ColumnPrefix = "Column '";
        private readonly Func<CancellationToken, Task<DbConnection>> connectionFactory;
        private readonly string keyColumnName;
        private readonly string schemaName;
        private readonly string tableName;
        private List<PostgreSqlColumn>? columns;

        /// <summary>Creates a PostgreSQL target adapter for a table.</summary>
        /// <param name="connectionString">PostgreSQL connection string.</param>
        /// <param name="tableName">Target table name; must be a valid PostgreSQL identifier.</param>
        /// <param name="keyColumnName">Key column used for readback, insert conflict handling and upsert.</param>
        /// <param name="schemaName">Schema name; defaults to public when null.</param>
        public PostgreSqlTargetAdapter(string connectionString, string tableName, string keyColumnName, string? schemaName = null)
            : this(PostgreSqlConnectionFactory.Create(connectionString), tableName, keyColumnName, schemaName)
        {
        }

        internal PostgreSqlTargetAdapter(Func<CancellationToken, Task<DbConnection>> connectionFactory, string tableName, string keyColumnName, string? schemaName = null)
        {
            if (connectionFactory == null)
            {
                throw new ArgumentNullException(nameof(connectionFactory));
            }

            if (string.IsNullOrWhiteSpace(tableName) || !PostgreSqlTypeMap.IsValidIdentifier(tableName))
            {
                throw new ArgumentException("The table name '" + tableName + "' is not a valid PostgreSQL identifier.", nameof(tableName));
            }

            if (string.IsNullOrWhiteSpace(keyColumnName) || !PostgreSqlTypeMap.IsValidIdentifier(keyColumnName))
            {
                throw new ArgumentException("The key column name '" + keyColumnName + "' is not a valid PostgreSQL identifier.", nameof(keyColumnName));
            }

            string resolvedSchema = schemaName == null ? "public" : schemaName;
            if (!PostgreSqlTypeMap.IsValidIdentifier(resolvedSchema))
            {
                throw new ArgumentException("The schema name '" + resolvedSchema + "' is not a valid PostgreSQL identifier.", nameof(schemaName));
            }

            this.connectionFactory = connectionFactory;
            this.tableName = tableName;
            this.keyColumnName = keyColumnName;
            this.schemaName = resolvedSchema;
        }

        /// <summary>Creates a PostgreSQL target adapter that resolves its secret from a credential provider.</summary>
        /// <param name="profile">Typed connection profile; the write credential reference is resolved at execution time.</param>
        /// <param name="credentialProvider">Credential provider that resolves the write secret.</param>
        /// <param name="username">Database username for the write credential.</param>
        /// <param name="tableName">Target table name; must be a valid PostgreSQL identifier.</param>
        /// <param name="keyColumnName">Key column used for readback, insert conflict handling and upsert.</param>
        /// <param name="schemaName">Schema name; defaults to public when null.</param>
        public PostgreSqlTargetAdapter(ConnectionProfile profile, ICredentialProvider credentialProvider, string username, string tableName, string keyColumnName, string? schemaName = null)
            : this(PostgreSqlConnectionFactory.Create(profile, credentialProvider, username, CredentialRole.Write), tableName, keyColumnName, schemaName)
        {
        }

        /// <summary>Gets capabilities: read, write, upsert, readback and transactions.</summary>
        public ProviderCapabilities Capabilities
        {
            get
            {
                return new ProviderCapabilities(canRead: true, canWrite: true, canUpsert: true, canReadBack: true, supportsTransactions: true);
            }
        }

        /// <summary>Gets the provider name.</summary>
        public string Name
        {
            get { return "PostgreSQL"; }
        }

        /// <summary>Discovers the table schema from read-only PostgreSQL metadata.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The discovered schema.</returns>
        public async Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            List<PostgreSqlColumn> loaded = await EnsureColumnsAsync(cancellationToken).ConfigureAwait(false);
            return new DataSchema(this.tableName, PostgreSqlMetadata.ToFields(loaded));
        }

        /// <summary>Reads a target row by key.</summary>
        /// <param name="targetKey">Target key string.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The existing row, or null when the key is absent.</returns>
        public async Task<JsonObject?> FindByKeyAsync(string targetKey, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(targetKey))
            {
                throw new ArgumentException("The target key must not be empty.", nameof(targetKey));
            }

            List<PostgreSqlColumn> loaded = await EnsureColumnsAsync(cancellationToken).ConfigureAwait(false);
            PostgreSqlColumn keyColumn = PostgreSqlMetadata.RequireKeyColumn(loaded, this.keyColumnName, "target");
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            using DbCommand command = connection.CreateCommand();
            StringBuilder findSql = new StringBuilder();
            findSql.Append("SELECT ");
            findSql.Append(BuildColumnList(loaded));
            findSql.Append(" FROM ");
            findSql.Append(PostgreSqlTypeMap.QuoteQualifiedIdentifier(this.schemaName, this.tableName));
            findSql.Append(" WHERE ");
            findSql.Append(PostgreSqlTypeMap.QuoteIdentifier(this.keyColumnName));
            findSql.Append(" = @key LIMIT 1");
            command.CommandText = findSql.ToString();
            command.CommandTimeout = PostgreSqlTypeMap.CommandTimeoutSeconds;
            PostgreSqlMetadata.AddKeyParameter(command, "@key", targetKey, keyColumn);
            using DbDataReader reader = await command.ExecuteReaderAsync(CommandBehavior.SingleResult | CommandBehavior.SequentialAccess, cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            JsonObject row = new JsonObject();
            for (int i = 0; i < loaded.Count; i++)
            {
                PostgreSqlColumn column = loaded[i];
                object? value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                row[column.Schema.Name] = PostgreSqlTypeMap.ToJsonNode(value, column.Schema.Type, column.Schema.Name);
            }

            return row;
        }

        /// <summary>Writes a row by target key inside a transaction.</summary>
        /// <param name="targetKey">Target key string.</param>
        /// <param name="row">Mapped row values.</param>
        /// <param name="mode">Insert or Upsert.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The write receipt.</returns>
        public async Task<WriteReceipt> WriteAsync(string targetKey, JsonObject row, ApplyMode mode, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (row == null)
            {
                throw new ArgumentNullException(nameof(row));
            }

            if (string.IsNullOrWhiteSpace(targetKey))
            {
                throw new ArgumentException("The target key must not be empty.", nameof(targetKey));
            }

            if (!IsSupportedMode(mode))
            {
                throw new InvalidOperationException("The apply mode '" + mode + "' is not supported.");
            }

            List<PostgreSqlColumn> loaded = await EnsureColumnsAsync(cancellationToken).ConfigureAwait(false);
            PostgreSqlColumn keyColumn = PostgreSqlMetadata.RequireKeyColumn(loaded, this.keyColumnName, "target");
            if (!row.TryGetPropertyValue(this.keyColumnName, out JsonNode? keyValue) || keyValue == null)
            {
                throw new InvalidOperationException("The mapped row does not contain the key column '" + this.keyColumnName + "'.");
            }

            List<PostgreSqlColumn> selected = SelectColumns(loaded, row);
            List<object> values = PrepareValues(selected, row);
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            DbTransaction? transaction = null;
            try
            {
                transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
                int affected = mode == ApplyMode.Insert
                    ? await ExecuteInsertAsync(connection, transaction, selected, values, cancellationToken).ConfigureAwait(false)
                    : await ExecuteUpsertAsync(connection, transaction, keyColumn, selected, values, cancellationToken).ConfigureAwait(false);
                if (ShouldRollback(mode, affected))
                {
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    return new WriteReceipt(WriteStatus.Failed, "Insert affected no rows for target key '" + targetKey + "'.");
                }

                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return new WriteReceipt(WriteStatus.Applied, mode == ApplyMode.Insert ? "Row inserted." : "Row upserted.");
            }
            catch (OperationCanceledException)
            {
                await RollbackQuietlyAsync(transaction).ConfigureAwait(false);
                throw;
            }
            catch (DbException exception)
            {
                await RollbackQuietlyAsync(transaction).ConfigureAwait(false);
                LogWriteFailure(exception, targetKey);
                return new WriteReceipt(WriteStatus.Failed, "Write failed for target key '" + targetKey + "': " + exception.GetType().Name + ".");
            }
            finally
            {
                if (transaction != null)
                {
                    await transaction.DisposeAsync().ConfigureAwait(false);
                }
            }
        }

        private static string BuildColumnList(List<PostgreSqlColumn> columns)
        {
            List<string> quoted = new List<string>(columns.Count);
            for (int i = 0; i < columns.Count; i++)
            {
                quoted.Add(PostgreSqlTypeMap.QuoteIdentifier(columns[i].Schema.Name));
            }

            return string.Join(", ", quoted);
        }

        private static string BuildParameterList(int count)
        {
            List<string> parameters = new List<string>(count);
            for (int i = 0; i < count; i++)
            {
                parameters.Add("@p" + i.ToString(CultureInfo.InvariantCulture));
            }

            return string.Join(", ", parameters);
        }

        private static List<PostgreSqlColumn> BuildSelectedColumns(List<PostgreSqlColumn> loaded, JsonObject row)
        {
            List<PostgreSqlColumn> selected = new List<PostgreSqlColumn>(loaded.Count);
            for (int i = 0; i < loaded.Count; i++)
            {
                if (row.ContainsKey(loaded[i].Schema.Name))
                {
                    selected.Add(loaded[i]);
                }
            }

            return selected;
        }

        private async Task<List<PostgreSqlColumn>> EnsureColumnsAsync(CancellationToken cancellationToken)
        {
            if (this.columns != null)
            {
                return this.columns;
            }

            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            List<PostgreSqlColumn> loaded = await PostgreSqlMetadata.LoadColumnsAsync(connection, this.schemaName, this.tableName, cancellationToken).ConfigureAwait(false);
            PostgreSqlMetadata.RequireKeyColumn(loaded, this.keyColumnName, "target");
            this.columns = loaded;
            return loaded;
        }

        private static void EnsureKnownColumns(List<PostgreSqlColumn> loaded, JsonObject row)
        {
            KeyValuePair<string, JsonNode?> unknownEntry = row.FirstOrDefault(entry => !loaded.Any(column => string.Equals(column.Schema.Name, entry.Key, StringComparison.Ordinal)));
            if (unknownEntry.Key != null)
            {
                throw new InvalidOperationException("The mapped row contains unknown column '" + unknownEntry.Key + "'.");
            }
        }

        private static void EnsureRequiredColumns(List<PostgreSqlColumn> loaded, JsonObject row)
        {
            for (int i = 0; i < loaded.Count; i++)
            {
                PostgreSqlColumn column = loaded[i];
                if (!row.ContainsKey(column.Schema.Name) && column.Schema.Required)
                {
                    throw new InvalidOperationException("Required column '" + column.Schema.Name + "' is missing from the mapped row.");
                }
            }
        }

        private async Task<int> ExecuteInsertAsync(DbConnection connection, DbTransaction transaction, List<PostgreSqlColumn> columns, List<object> values, CancellationToken cancellationToken)
        {
            using DbCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            StringBuilder insertSql = new StringBuilder();
            insertSql.Append("INSERT INTO ");
            insertSql.Append(PostgreSqlTypeMap.QuoteQualifiedIdentifier(this.schemaName, this.tableName));
            insertSql.Append(" (");
            insertSql.Append(BuildColumnList(columns));
            insertSql.Append(") VALUES (");
            insertSql.Append(BuildParameterList(columns.Count));
            insertSql.Append(")");
            command.CommandText = insertSql.ToString();
            command.CommandTimeout = PostgreSqlTypeMap.CommandTimeoutSeconds;
            for (int i = 0; i < columns.Count; i++)
            {
                PostgreSqlMetadata.AddColumnParameter(command, "@p" + i.ToString(CultureInfo.InvariantCulture), values[i], columns[i]);
            }

            return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        private async Task<int> ExecuteUpsertAsync(DbConnection connection, DbTransaction transaction, PostgreSqlColumn keyColumn, List<PostgreSqlColumn> columns, List<object> values, CancellationToken cancellationToken)
        {
            List<string> assignments = new List<string>();
            for (int i = 0; i < columns.Count; i++)
            {
                string name = columns[i].Schema.Name;
                if (!string.Equals(name, keyColumn.Schema.Name, StringComparison.Ordinal))
                {
                    string quoted = PostgreSqlTypeMap.QuoteIdentifier(name);
                    assignments.Add(quoted + " = EXCLUDED." + quoted);
                }
            }

            string conflictAction = assignments.Count == 0
                ? "ON CONFLICT (" + PostgreSqlTypeMap.QuoteIdentifier(keyColumn.Schema.Name) + ") DO NOTHING"
                : "ON CONFLICT (" + PostgreSqlTypeMap.QuoteIdentifier(keyColumn.Schema.Name) + ") DO UPDATE SET " + string.Join(", ", assignments);
            using DbCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            StringBuilder upsertSql = new StringBuilder();
            upsertSql.Append("INSERT INTO ");
            upsertSql.Append(PostgreSqlTypeMap.QuoteQualifiedIdentifier(this.schemaName, this.tableName));
            upsertSql.Append(" (");
            upsertSql.Append(BuildColumnList(columns));
            upsertSql.Append(") VALUES (");
            upsertSql.Append(BuildParameterList(columns.Count));
            upsertSql.Append(") ");
            upsertSql.Append(conflictAction);
            command.CommandText = upsertSql.ToString();
            command.CommandTimeout = PostgreSqlTypeMap.CommandTimeoutSeconds;
            for (int i = 0; i < columns.Count; i++)
            {
                PostgreSqlMetadata.AddColumnParameter(command, "@p" + i.ToString(CultureInfo.InvariantCulture), values[i], columns[i]);
            }

            return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        private static bool IsSupportedMode(ApplyMode mode)
        {
            return mode == ApplyMode.Insert || mode == ApplyMode.Upsert;
        }

        private void LogRollbackFailure(Exception exception)
        {
            string message = "PostgreSqlTargetAdapter.WriteAsync: rollback failed for table '" + this.tableName + "': " + exception.GetType().Name + ".";
            LogMessage.Warning(message, ("provider", "PostgreSQL"), ("table", this.tableName));
        }

        private void LogWriteFailure(DbException exception, string targetKey)
        {
            string message = "PostgreSqlTargetAdapter.WriteAsync: write failed for table '" + this.tableName + "': " + exception.GetType().Name + ": " + ConnectionStringRedactor.Redact(exception.Message);
            LogMessage.Warning(message, ("provider", "PostgreSQL"), ("table", this.tableName), ("key", targetKey));
        }

        private async Task<DbConnection> OpenConnectionAsync(CancellationToken cancellationToken)
        {
            DbConnection connection = await this.connectionFactory(cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException("The PostgreSQL connection factory returned null.");
            if (connection.State != ConnectionState.Open)
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            }

            return connection;
        }

        private static decimal PowerOfTen(int exponent)
        {
            decimal value = 1m;
            for (int i = 0; i < exponent; i++)
            {
                value *= 10m;
            }

            return value;
        }

        private static List<object> PrepareValues(List<PostgreSqlColumn> columns, JsonObject row)
        {
            List<object> values = new List<object>(columns.Count);
            for (int i = 0; i < columns.Count; i++)
            {
                PostgreSqlColumn column = columns[i];
                row.TryGetPropertyValue(column.Schema.Name, out JsonNode? node);
                if (node == null)
                {
                    if (column.Schema.Required)
                    {
                        throw new InvalidOperationException("Required column '" + column.Schema.Name + "' is null.");
                    }

                    values.Add(DBNull.Value);
                    continue;
                }

                object value = PostgreSqlTypeMap.ToParameterValue(node, column.Schema.Type, column.Schema.Name, column.NativeType);
                ValidateColumnValue(value, column);
                values.Add(PostgreSqlMetadata.ConvertNarrowValue(value, column));
            }

            return values;
        }

        private async Task RollbackQuietlyAsync(DbTransaction? transaction)
        {
            if (transaction == null)
            {
                return;
            }

            try
            {
                await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (DbException exception)
            {
                LogRollbackFailure(exception);
            }
            catch (InvalidOperationException exception)
            {
                LogRollbackFailure(exception);
            }
        }

        private static List<PostgreSqlColumn> SelectColumns(List<PostgreSqlColumn> loaded, JsonObject row)
        {
            EnsureRequiredColumns(loaded, row);
            EnsureKnownColumns(loaded, row);
            List<PostgreSqlColumn> selected = BuildSelectedColumns(loaded, row);
            if (selected.Count == 0)
            {
                throw new InvalidOperationException("The mapped row does not contain any target columns.");
            }

            return selected;
        }

        private static bool ShouldRollback(ApplyMode mode, int affected)
        {
            return affected < 1 && mode == ApplyMode.Insert;
        }

        private static void ValidateColumnValue(object value, PostgreSqlColumn column)
        {
            if (value is DBNull)
            {
                return;
            }

            if (column.Schema.Type == FieldType.Decimal)
            {
                ValidateDecimalValue(value, column);
            }

            if (column.Schema.Type == FieldType.DateTimeUtc)
            {
                ValidateDateTimeValue(value, column);
            }
        }

        private static void ValidateDateTimeValue(object value, PostgreSqlColumn column)
        {
            DateTime timestamp = (DateTime)value;
            int precision = column.DateTimePrecision.HasValue ? column.DateTimePrecision.Value : 6;
            if (precision < 0 || precision > 7)
            {
                throw new InvalidOperationException(ColumnPrefix + column.Schema.Name + "' has unsupported timestamp precision " + precision.ToString(CultureInfo.InvariantCulture) + ".");
            }

            long ticksPerUnit = 1;
            for (int i = precision; i < 7; i++)
            {
                ticksPerUnit *= 10;
            }

            long fractionalTicks = timestamp.Ticks % TimeSpan.TicksPerSecond;
            if (fractionalTicks % ticksPerUnit != 0)
            {
                throw new InvalidOperationException(ColumnPrefix + column.Schema.Name + "' timestamp precision exceeds the declared precision " + precision.ToString(CultureInfo.InvariantCulture) + ".");
            }
        }

        private static void ValidateDecimalValue(object value, PostgreSqlColumn column)
        {
            decimal number = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            int scale = column.Schema.Scale ?? throw new InvalidOperationException("Decimal column '" + column.Schema.Name + "' has no declared scale.");
            int precision = column.Precision ?? throw new InvalidOperationException("Decimal column '" + column.Schema.Name + "' has no declared precision.");
            if (decimal.Round(number, scale, MidpointRounding.AwayFromZero) != number)
            {
                throw new InvalidOperationException(ColumnPrefix + column.Schema.Name + "' value has more than " + scale.ToString(CultureInfo.InvariantCulture) + " decimal places.");
            }

            int integerDigits = precision - scale;
            if (integerDigits < 0)
            {
                throw new InvalidOperationException(ColumnPrefix + column.Schema.Name + "' has an invalid precision and scale.");
            }

            if (number != 0m && Math.Abs(number) >= PowerOfTen(integerDigits))
            {
                throw new InvalidOperationException(ColumnPrefix + column.Schema.Name + "' value does not fit precision " + precision.ToString(CultureInfo.InvariantCulture) + " and scale " + scale.ToString(CultureInfo.InvariantCulture) + ".");
            }
        }
    }
}
