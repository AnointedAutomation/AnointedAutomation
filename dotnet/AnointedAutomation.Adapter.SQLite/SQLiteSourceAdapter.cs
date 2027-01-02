// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using AnointedAutomation.ETL;
using AnointedAutomation.Utility.TypeMapping;
using Microsoft.Data.Sqlite;

namespace AnointedAutomation.Adapter.SQLite
{
    /// <summary>A read-only SQLite source adapter. Opens the database with <see cref="SqliteOpenMode.ReadOnly"/> so no
    /// write can ever be issued through this adapter.</summary>
    public sealed class SQLiteSourceAdapter : ISourceAdapter
    {
        private const string RowIdColumn = "rowid";

        private readonly long? fileSize;
        private readonly string connectionString;
        private readonly string? dataSource;
        private readonly List<FieldSchema> schema;
        private readonly string tableName;

        /// <summary>Creates a read-only source adapter for a table.</summary>
        /// <param name="connectionString">SQLite connection string.</param>
        /// <param name="tableName">Source table name. Must be a valid SQLite identifier.</param>
        public SQLiteSourceAdapter(string connectionString, string tableName)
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

            SqliteConnectionStringBuilder builder = new SqliteConnectionStringBuilder(connectionString)
            {
                Mode = SqliteOpenMode.ReadOnly
            };
            this.connectionString = builder.ConnectionString;
            this.tableName = tableName;

            SqliteConnectionStringBuilder readOnlyBuilder = new SqliteConnectionStringBuilder(connectionString);
            this.dataSource = readOnlyBuilder.DataSource;
            this.schema = LoadSchema();
            this.fileSize = FileSize(readOnlyBuilder.DataSource);
        }

        /// <summary>Gets capabilities: read only, readback supported, no writes or transactions.</summary>
        public ProviderCapabilities Capabilities
        {
            get
            {
                return new ProviderCapabilities(canRead: true, canWrite: false, canUpsert: false, canReadBack: true, supportsTransactions: false);
            }
        }

        /// <summary>Gets the provider name.</summary>
        public string Name
        {
            get { return "SQLite"; }
        }

        /// <summary>Gets the discovered source schema.</summary>
        public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<DataSchema>(new DataSchema(this.tableName, this.schema));
        }

        /// <summary>Gets a stable fingerprint of the source file and schema.</summary>
        public Task<string> GetFingerprintAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<string>(ComputeFingerprint());
        }

        /// <summary>Reads all rows in stable <c>rowid</c> order.</summary>
        public IAsyncEnumerable<SourceRecord> ReadAsync(CancellationToken cancellationToken)
        {
            return ReadRowsAsync(cancellationToken);
        }

        private string ComputeFingerprint()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(this.dataSource == null ? string.Empty : this.dataSource);
            sb.Append('|');
            sb.Append(this.tableName);
            sb.Append('|');
            sb.Append(new DataSchema(this.tableName, this.schema).Fingerprint());
            sb.Append('|');
            sb.Append(this.fileSize.HasValue ? this.fileSize.Value.ToString(CultureInfo.InvariantCulture) : string.Empty);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
        }

        private static long? FileSize(string? dataSource)
        {
            if (string.IsNullOrEmpty(dataSource) || string.Equals(dataSource, ":memory:", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (!File.Exists(dataSource))
            {
                return null;
            }

            return new FileInfo(dataSource).Length;
        }

        private List<FieldSchema> LoadSchema()
        {
            using SqliteConnection connection = new SqliteConnection(this.connectionString);
            connection.Open();
            try
            {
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
                    int notnull = reader.GetInt32(3);
                    FieldType type = SQLiteTypeMap.ToFieldType(declaredType);
                    int? scale = type == FieldType.Decimal ? SQLiteTypeMap.RealScale : null;
                    fields.Add(new FieldSchema(columnName, type, notnull == 1, scale));
                }

                return fields;
            }
            finally
            {
                connection.Close();
            }
        }

        private async IAsyncEnumerable<SourceRecord> ReadRowsAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using SqliteConnection connection = new SqliteConnection(this.connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            string columnList = string.Join(", ", this.schema.Select(field => SQLiteTypeMap.QuoteIdentifier(field.Name)).ToArray());
#pragma warning disable S2077 // Table and column names are validated identifiers, not user input.
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT \"" + RowIdColumn + "\", " + columnList + " FROM " + SQLiteTypeMap.QuoteIdentifier(this.tableName) + " ORDER BY \"" + RowIdColumn + "\"";
#pragma warning restore S2077
            command.CommandTimeout = TypeMapUtilities.CommandTimeoutSeconds;

            await using SqliteDataReader reader = await command.ExecuteReaderAsync(System.Data.CommandBehavior.SequentialAccess | System.Data.CommandBehavior.SingleResult, cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                string sourceId = reader.GetInt64(0).ToString(CultureInfo.InvariantCulture);
                JsonObject data = new JsonObject();
                for (int i = 1; i < this.schema.Count + 1; i++)
                {
                    FieldSchema field = this.schema[i - 1];
                    JsonNode? value = SQLiteTypeMap.ToJsonNode(reader.GetValue(i), field.Type, field.Name);
                    data[field.Name] = value;
                }

                yield return new SourceRecord(sourceId, data);
            }
        }
    }
}
