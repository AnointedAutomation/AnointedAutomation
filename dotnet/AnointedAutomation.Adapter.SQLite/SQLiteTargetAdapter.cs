// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using AnointedAutomation.Logging;
using AnointedAutomation.Utility.TypeMapping;
using Microsoft.Data.Sqlite;

namespace AnointedAutomation.Adapter.SQLite
{
    /// <summary>A SQLite target adapter. Writes are parameterized and transaction-protected; the target table must
    /// already exist (the engine performs no DDL). Upsert requires the key column to be unique.</summary>
    public sealed class SQLiteTargetAdapter : ITargetAdapter
    {
        private const string TableKey = "table";
        private readonly string connectionString;
        private readonly string keyColumnName;
        private readonly string tableName;
        private List<FieldSchema>? schema;

        /// <summary>Creates a target adapter for a table.</summary>
        /// <param name="connectionString">SQLite connection string.</param>
        /// <param name="tableName">Target table name. Must be a valid SQLite identifier.</param>
        /// <param name="keyColumnName">Key column used for readback, insert-conflict detection and upsert.</param>
        public SQLiteTargetAdapter(string connectionString, string tableName, string keyColumnName)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("The connection string must not be empty.", nameof(connectionString));
            }

            if (string.IsNullOrWhiteSpace(tableName))
            {
                throw new ArgumentException("The table name must not be empty.", nameof(tableName));
            }

            if (!SQLiteTypeMap.IsValidIdentifier(tableName))
            {
                throw new ArgumentException("The table name '" + tableName + "' is not a valid SQLite identifier.", nameof(tableName));
            }

            if (!SQLiteTypeMap.IsValidIdentifier(keyColumnName))
            {
                throw new ArgumentException("The key column name '" + keyColumnName + "' is not a valid SQLite identifier.", nameof(keyColumnName));
            }

            this.connectionString = connectionString;
            this.tableName = tableName;
            this.keyColumnName = keyColumnName;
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
            get { return "SQLite"; }
        }

        /// <summary>Gets the discovered target schema.</summary>
        public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<DataSchema>(new DataSchema(this.tableName, LoadSchema()));
        }

        /// <summary>Checks whether a target key exists.</summary>
        public Task<JsonObject?> FindByKeyAsync(string targetKey, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(FindByKey(targetKey));
        }

        /// <summary>Writes a row by target key using insert or upsert inside a transaction.</summary>
        public Task<WriteReceipt> WriteAsync(string targetKey, JsonObject row, ApplyMode mode, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (row == null)
            {
                throw new ArgumentNullException(nameof(row));
            }

            List<FieldSchema> fields = LoadSchema();
            List<string> columns = new List<string>();
            for (int i = 0; i < fields.Count; i++)
            {
                string name = fields[i].Name;
                if (row.ContainsKey(name))
                {
                    columns.Add(name);
                }
            }

            if (!columns.Contains(this.keyColumnName))
            {
                throw new InvalidOperationException("The mapped row does not contain the key column '" + this.keyColumnName + "'.");
            }

            using SqliteConnection connection = new SqliteConnection(this.connectionString);
            connection.Open();
            SqliteTransaction? transaction = null;
            try
            {
                transaction = connection.BeginTransaction();
                WriteReceipt receipt;
                if (mode == ApplyMode.Insert)
                {
                    receipt = InsertRow(connection, transaction, fields, columns, row);
                }
                else if (mode == ApplyMode.Upsert)
                {
                    receipt = UpsertRow(connection, transaction, fields, columns, row);
                }
                else
                {
                    throw new InvalidOperationException("The apply mode '" + mode + "' is not supported.");
                }

                transaction.Commit();
                return Task.FromResult(receipt);
            }
            catch (SqliteException exception)
            {
                if (transaction != null)
                {
                    try
                    {
                        transaction.Rollback();
                    }
                    catch (SqliteException rollbackException)
                    {
                        LogMessage.Warning("SQLiteTargetAdapter.WriteAsync: rollback failed.", rollbackException, (TableKey, this.tableName), ("key", targetKey));
                    }
                }

                LogMessage.Warning("SQLiteTargetAdapter.WriteAsync: the transaction failed; no rows written.", exception, (TableKey, this.tableName), ("key", targetKey));
                return Task.FromResult(new WriteReceipt(WriteStatus.Failed, "Write failed for target key '" + targetKey + "': " + exception.Message));
            }
            finally
            {
                if (transaction != null)
                {
                    transaction.Dispose();
                }
            }
        }

        private static void BindParameters(SqliteCommand command, List<FieldSchema> fields, List<string> columns, JsonObject row)
        {
            Dictionary<string, FieldType> types = new Dictionary<string, FieldType>();
            for (int i = 0; i < fields.Count; i++)
            {
                types[fields[i].Name] = fields[i].Type;
            }

            for (int i = 0; i < columns.Count; i++)
            {
                string name = columns[i];
                FieldType type = types.TryGetValue(name, out FieldType found) ? found : FieldType.String;
                SqliteParameter parameter = command.CreateParameter();
                parameter.ParameterName = "@p" + i;
                parameter.Value = SQLiteTypeMap.ToParameterValue(row[name], type, name);
                command.Parameters.Add(parameter);
            }
        }

        private static string ColumnList(List<string> columns)
        {
            List<string> quoted = new List<string>();
            for (int i = 0; i < columns.Count; i++)
            {
                quoted.Add(SQLiteTypeMap.QuoteIdentifier(columns[i]));
            }

            return string.Join(", ", quoted);
        }

        private JsonObject? FindByKey(string targetKey)
        {
            List<FieldSchema> fields = LoadSchema();
            List<string> columns = new List<string>();
            for (int i = 0; i < fields.Count; i++)
            {
                columns.Add(fields[i].Name);
            }

            using SqliteConnection connection = new SqliteConnection(this.connectionString);
            connection.Open();
            string sql = $"SELECT {ColumnList(columns)} FROM {SQLiteTypeMap.QuoteIdentifier(this.tableName)} WHERE {SQLiteTypeMap.QuoteIdentifier(this.keyColumnName)} = @key LIMIT 1";
            using SqliteCommand command = connection.CreateCommand();
#pragma warning disable S2077 // Table and column names are validated identifiers, not user input.
            command.CommandText = sql;
#pragma warning restore S2077
            command.Parameters.Add(new SqliteParameter("@key", targetKey));
            command.CommandTimeout = TypeMapUtilities.CommandTimeoutSeconds;

            using SqliteDataReader reader = command.ExecuteReader();
            if (!reader.Read())
            {
                return null;
            }

            JsonObject row = new JsonObject();
            for (int i = 0; i < fields.Count; i++)
            {
                JsonNode? value = SQLiteTypeMap.ToJsonNode(reader.GetValue(i), fields[i].Type, fields[i].Name);
                row[fields[i].Name] = value;
            }

            return row;
        }

        private static string FormatNode(JsonNode? value)
        {
            return value == null ? "<null>" : value.ToJsonString();
        }

        private WriteReceipt InsertRow(SqliteConnection connection, SqliteTransaction transaction, List<FieldSchema> fields, List<string> columns, JsonObject row)
        {
            List<string> parameters = new List<string>();
            for (int i = 0; i < columns.Count; i++)
            {
                parameters.Add("@p" + i);
            }

            string sql = $"INSERT INTO {SQLiteTypeMap.QuoteIdentifier(this.tableName)} ({ColumnList(columns)}) VALUES ({string.Join(", ", parameters)})";
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
#pragma warning disable S2077 // Table and column names are validated identifiers, not user input.
            command.CommandText = sql;
#pragma warning restore S2077
            command.CommandTimeout = TypeMapUtilities.CommandTimeoutSeconds;
            BindParameters(command, fields, columns, row);
            try
            {
                command.ExecuteNonQuery();
                return new WriteReceipt(WriteStatus.Applied, "Row inserted.");
            }
            catch (SqliteException exception)
            {
                LogMessage.Warning("SQLiteTargetAdapter.InsertRow: insert failed.", exception, (TableKey, this.tableName), ("key", TargetKeyValue(row)));
                return new WriteReceipt(WriteStatus.Failed, "Insert failed for target key '" + TargetKeyValue(row) + "': " + exception.Message);
            }
        }

        private List<FieldSchema> LoadSchema()
        {
            if (this.schema != null)
            {
                return this.schema;
            }

            using SqliteConnection connection = new SqliteConnection(this.connectionString);
            connection.Open();
            using SqliteCommand exists = connection.CreateCommand();
            exists.CommandText = "SELECT 1 FROM sqlite_master WHERE type='table' AND name=@name";
            exists.Parameters.Add(new SqliteParameter("@name", this.tableName));
            object? found = exists.ExecuteScalar();
            if (found == null)
            {
                throw new InvalidOperationException("The SQLite table '" + this.tableName + "' does not exist.");
            }

            using SqliteCommand info = connection.CreateCommand();
#pragma warning disable S2077 // Table name is a validated identifier, not user input.
            info.CommandText = "PRAGMA table_info(" + SQLiteTypeMap.QuoteIdentifier(this.tableName) + ")";
#pragma warning restore S2077
            using SqliteDataReader reader = info.ExecuteReader();
            List<FieldSchema> fields = new List<FieldSchema>();
            while (reader.Read())
            {
                string columnName = reader.GetString(1);
                string? declaredType = reader.IsDBNull(2) ? null : reader.GetString(2);
                FieldType type = SQLiteTypeMap.ToFieldType(declaredType);
                int? scale = type == FieldType.Decimal ? SQLiteTypeMap.RealScale : null;
                fields.Add(new FieldSchema(columnName, type, reader.GetInt32(3) == 1, scale));
            }

            this.schema = fields;
            return fields;
        }

        private string TargetKeyValue(JsonObject row)
        {
            if (row.TryGetPropertyValue(this.keyColumnName, out JsonNode? value))
            {
                return FormatNode(value);
            }

            return "<unknown>";
        }

        private WriteReceipt UpsertRow(SqliteConnection connection, SqliteTransaction transaction, List<FieldSchema> fields, List<string> columns, JsonObject row)
        {
            List<string> update = new List<string>();
            for (int i = 0; i < columns.Count; i++)
            {
                if (!string.Equals(columns[i], this.keyColumnName, StringComparison.Ordinal))
                {
                    update.Add(SQLiteTypeMap.QuoteIdentifier(columns[i]) + " = excluded." + SQLiteTypeMap.QuoteIdentifier(columns[i]));
                }
            }

            List<string> parameters = new List<string>();
            for (int i = 0; i < columns.Count; i++)
            {
                parameters.Add("@p" + i);
            }

            string sql = $"INSERT INTO {SQLiteTypeMap.QuoteIdentifier(this.tableName)} ({ColumnList(columns)}) VALUES ({string.Join(", ", parameters)}) ON CONFLICT({SQLiteTypeMap.QuoteIdentifier(this.keyColumnName)}) DO UPDATE SET {string.Join(", ", update)}";
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
#pragma warning disable S2077 // Table and column names are validated identifiers, not user input.
            command.CommandText = sql;
#pragma warning restore S2077
            command.CommandTimeout = TypeMapUtilities.CommandTimeoutSeconds;
            BindParameters(command, fields, columns, row);
            try
            {
                command.ExecuteNonQuery();
                return new WriteReceipt(WriteStatus.Applied, "Row upserted.");
            }
            catch (SqliteException exception)
            {
                LogMessage.Warning("SQLiteTargetAdapter.UpsertRow: upsert failed.", exception, (TableKey, this.tableName), ("key", TargetKeyValue(row)));
                return new WriteReceipt(WriteStatus.Failed, "Upsert failed for target key '" + TargetKeyValue(row) + "': " + exception.Message);
            }
        }
    }
}
