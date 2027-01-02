// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;

namespace AnointedAutomation.Adapter.PostgreSql
{
    /// <summary>A read-only PostgreSQL source adapter. Schema discovery reads information_schema only, every
    /// connection sets a read-only session, and rows are read by a stable keyset scan ordered by the key column.</summary>
    public sealed class PostgreSqlSourceAdapter : ISourceAdapter
    {
        private readonly int pageSize;
        private readonly Func<CancellationToken, Task<DbConnection>> connectionFactory;
        private readonly string keyColumnName;
        private readonly string schemaName;
        private readonly string tableName;
        private List<PostgreSqlColumn>? columns;

        /// <summary>Creates a read-only PostgreSQL source adapter for a table.</summary>
        /// <param name="connectionString">PostgreSQL connection string.</param>
        /// <param name="tableName">Source table name; must be a valid PostgreSQL identifier.</param>
        /// <param name="keyColumnName">Stable key column used for identity and keyset ordering.</param>
        /// <param name="schemaName">Schema name; defaults to public when null.</param>
        /// <param name="pageSize">Number of rows read per keyset page.</param>
        public PostgreSqlSourceAdapter(string connectionString, string tableName, string keyColumnName, string? schemaName = null, int pageSize = 500)
            : this(PostgreSqlConnectionFactory.Create(connectionString), tableName, keyColumnName, schemaName, pageSize)
        {
        }

        internal PostgreSqlSourceAdapter(Func<CancellationToken, Task<DbConnection>> connectionFactory, string tableName, string keyColumnName, string? schemaName = null, int pageSize = 500)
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

            if (pageSize < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be at least 1.");
            }

            this.connectionFactory = connectionFactory;
            this.tableName = tableName;
            this.keyColumnName = keyColumnName;
            this.schemaName = resolvedSchema;
            this.pageSize = pageSize;
        }

        /// <summary>Creates a read-only PostgreSQL source adapter that resolves its secret from a credential provider.</summary>
        /// <param name="profile">Typed connection profile; the read credential reference is resolved at execution time.</param>
        /// <param name="credentialProvider">Credential provider that resolves the read secret.</param>
        /// <param name="username">Database username for the read credential.</param>
        /// <param name="tableName">Source table name; must be a valid PostgreSQL identifier.</param>
        /// <param name="keyColumnName">Stable key column used for identity and keyset ordering.</param>
        /// <param name="schemaName">Schema name; defaults to public when null.</param>
        /// <param name="pageSize">Number of rows read per keyset page.</param>
        public PostgreSqlSourceAdapter(ConnectionProfile profile, ICredentialProvider credentialProvider, string username, string tableName, string keyColumnName, string? schemaName = null, int pageSize = 500)
            : this(PostgreSqlConnectionFactory.Create(profile, credentialProvider, username, CredentialRole.Read), tableName, keyColumnName, schemaName, pageSize)
        {
        }

        /// <summary>Gets capabilities: read only, no writes, no upsert and no transactions.</summary>
        public ProviderCapabilities Capabilities
        {
            get
            {
                return new ProviderCapabilities(canRead: true, canWrite: false, canUpsert: false, canReadBack: false, supportsTransactions: false);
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

        /// <summary>Returns a stable fingerprint of the discovered schema and all rows in key order.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The fingerprint.</returns>
        public async Task<string> GetFingerprintAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            List<PostgreSqlColumn> loaded = await EnsureColumnsAsync(cancellationToken).ConfigureAwait(false);
            using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            string schemaFingerprint = new DataSchema(this.tableName, PostgreSqlMetadata.ToFields(loaded)).Fingerprint();
            AppendHash(hash, "PostgreSQL|" + this.schemaName + "|" + this.tableName + "|" + schemaFingerprint);
            for (int i = 0; i < loaded.Count; i++)
            {
                AppendHash(hash, loaded[i].Schema.Name + ":" + loaded[i].NativeType);
            }

            await foreach (SourceRecord record in ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                AppendHash(hash, record.SourceId);
                AppendHash(hash, record.Data.ToJsonString());
            }

            return Convert.ToHexString(hash.GetHashAndReset());
        }

        /// <summary>Streams rows in a stable keyset scan ordered by the key column.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Stable-ordered source records.</returns>
        public async IAsyncEnumerable<SourceRecord> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            List<PostgreSqlColumn> loaded = await EnsureColumnsAsync(cancellationToken).ConfigureAwait(false);
            PostgreSqlColumn keyColumn = PostgreSqlMetadata.RequireKeyColumn(loaded, this.keyColumnName, "source");
            string columnList = BuildColumnList(loaded);
            string qualifiedName = PostgreSqlTypeMap.QuoteQualifiedIdentifier(this.schemaName, this.tableName);
            string keySql = PostgreSqlTypeMap.QuoteIdentifier(this.keyColumnName);
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            object? afterValue = null;
            bool hasAfter = false;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                using DbCommand command = connection.CreateCommand();
                string sql = "SELECT " + columnList + " FROM " + qualifiedName;
                if (hasAfter)
                {
                    sql += " WHERE " + keySql + " > @after";
                }

                sql += " ORDER BY " + keySql + " LIMIT @limit";
                command.CommandText = sql;
                command.CommandTimeout = PostgreSqlTypeMap.CommandTimeoutSeconds;
                if (hasAfter)
                {
                    AddAfterParameter(command, keyColumn, afterValue);
                }

                PostgreSqlMetadata.AddLimitParameter(command, "@limit", this.pageSize);
                int rowCount = 0;
                using DbDataReader reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess | CommandBehavior.SingleResult, cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    rowCount++;
                    (JsonObject data, object? rawKey) = ReadRow(reader, loaded, this.keyColumnName);
                    string sourceId = PostgreSqlTypeMap.FormatKeyValue(rawKey, this.keyColumnName);
                    afterValue = rawKey;
                    hasAfter = true;
                    yield return new SourceRecord(sourceId, data);
                }

                if (rowCount < this.pageSize)
                {
                    yield break;
                }
            }
        }


        private static void AddAfterParameter(DbCommand command, PostgreSqlColumn keyColumn, object? rawKey)
        {
            JsonNode? node = PostgreSqlTypeMap.ToJsonNode(rawKey, keyColumn.Schema.Type, keyColumn.Schema.Name);
            object value = PostgreSqlTypeMap.ToParameterValue(node, keyColumn.Schema.Type, keyColumn.Schema.Name, keyColumn.NativeType);
            PostgreSqlMetadata.AddColumnParameter(command, "@after", value, keyColumn);
        }

        private static void AppendHash(IncrementalHash hash, string value)
        {
            byte[] lengthBytes = BitConverter.GetBytes(Encoding.UTF8.GetByteCount(value));
            hash.AppendData(lengthBytes);
            hash.AppendData(Encoding.UTF8.GetBytes(value));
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

        private async Task<List<PostgreSqlColumn>> EnsureColumnsAsync(CancellationToken cancellationToken)
        {
            if (this.columns != null)
            {
                return this.columns;
            }

            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            List<PostgreSqlColumn> loaded = await PostgreSqlMetadata.LoadColumnsAsync(connection, this.schemaName, this.tableName, cancellationToken).ConfigureAwait(false);
            PostgreSqlMetadata.RequireKeyColumn(loaded, this.keyColumnName, "source");
            this.columns = loaded;
            return loaded;
        }

        private async Task<DbConnection> OpenConnectionAsync(CancellationToken cancellationToken)
        {
            DbConnection connection = await this.connectionFactory(cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException("The PostgreSQL connection factory returned null.");
            bool opened = false;
            try
            {
                if (connection.State != ConnectionState.Open)
                {
                    await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                }

                using DbCommand command = connection.CreateCommand();
                command.CommandText = "SET SESSION CHARACTERISTICS AS TRANSACTION READ ONLY";
                command.CommandTimeout = PostgreSqlTypeMap.CommandTimeoutSeconds;
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                opened = true;
                return connection;
            }
            finally
            {
                if (!opened)
                {
                    await connection.DisposeAsync().ConfigureAwait(false);
                }
            }
        }
        private static (JsonObject Data, object? RawKey) ReadRow(DbDataReader reader, List<PostgreSqlColumn> loaded, string keyColumnName)
        {
            JsonObject data = new JsonObject();
            object? rawKey = null;
            for (int i = 0; i < loaded.Count; i++)
            {
                PostgreSqlColumn column = loaded[i];
                object? rawValue = reader.IsDBNull(i) ? null : reader.GetValue(i);
                if (string.Equals(column.Schema.Name, keyColumnName, StringComparison.Ordinal))
                {
                    rawKey = rawValue;
                }

                data[column.Schema.Name] = PostgreSqlTypeMap.ToJsonNode(rawValue, column.Schema.Type, column.Schema.Name);
            }

            return (data, rawKey);
        }
    }
}
