// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using Npgsql;

namespace AnointedAutomation.Adapter.PostgreSql
{
    /// <summary>Discovered PostgreSQL column metadata with its declared native type.</summary>
    internal sealed class PostgreSqlColumn
    {
        internal PostgreSqlColumn(FieldSchema schema, string nativeType, int? precision, int? scale, int? dateTimePrecision)
        {
            Schema = schema;
            NativeType = nativeType;
            Precision = precision;
            Scale = scale;
            DateTimePrecision = dateTimePrecision;
        }

        internal int? DateTimePrecision { get; }

        internal string NativeType { get; }

        internal int? Precision { get; }

        internal int? Scale { get; }

        internal FieldSchema Schema { get; }
    }

    /// <summary>Reads metadata and configures provider parameters for the PostgreSQL adapters.</summary>
    internal static class PostgreSqlMetadata
    {
        internal static void AddColumnParameter(DbCommand command, string parameterName, object value, PostgreSqlColumn column)
        {
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = parameterName;
            parameter.Value = ConvertNarrowValue(value, column);
            ConfigureParameter(parameter, column.NativeType);
            command.Parameters.Add(parameter);
        }

        internal static void AddKeyParameter(DbCommand command, string parameterName, string targetKey, PostgreSqlColumn column)
        {
            object value = PostgreSqlTypeMap.FromKeyString(targetKey, column.Schema.Type, column.Schema.Name, column.NativeType);
            AddColumnParameter(command, parameterName, value, column);
        }

        internal static void AddLimitParameter(DbCommand command, string parameterName, int limit)
        {
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = parameterName;
            parameter.Value = limit;
            if (parameter is NpgsqlParameter npgsqlParameter)
            {
                npgsqlParameter.DataTypeName = "int4";
            }

            command.Parameters.Add(parameter);
        }

        internal static object ConvertNarrowValue(object value, PostgreSqlColumn column)
        {
            if (value is DBNull)
            {
                return value;
            }

            if (column.Schema.Type == FieldType.Integer)
            {
                long integer = Convert.ToInt64(value, CultureInfo.InvariantCulture);
                if (string.Equals(column.NativeType, "int2", StringComparison.Ordinal))
                {
                    if (integer < short.MinValue || integer > short.MaxValue)
                    {
                        throw new InvalidOperationException("Column '" + column.Schema.Name + "' value is outside the PostgreSQL smallint range.");
                    }

                    return (short)integer;
                }

                if (string.Equals(column.NativeType, "int4", StringComparison.Ordinal))
                {
                    if (integer < int.MinValue || integer > int.MaxValue)
                    {
                        throw new InvalidOperationException("Column '" + column.Schema.Name + "' value is outside the PostgreSQL integer range.");
                    }

                    return (int)integer;
                }
            }

            return value;
        }

        internal static async Task<List<PostgreSqlColumn>> LoadColumnsAsync(DbConnection connection, string schemaName, string tableName, CancellationToken cancellationToken)
        {
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT column_name, data_type, udt_name, is_nullable, numeric_precision, numeric_scale, datetime_precision "
                + "FROM information_schema.columns WHERE table_schema = @schema AND table_name = @table ORDER BY ordinal_position";
            command.CommandTimeout = PostgreSqlTypeMap.CommandTimeoutSeconds;
            AddTextParameter(command, "@schema", schemaName);
            AddTextParameter(command, "@table", tableName);

            using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            List<PostgreSqlColumn> columns = new List<PostgreSqlColumn>();
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                string columnName = ReadRequiredString(reader, 0);
                if (!PostgreSqlTypeMap.IsValidIdentifier(columnName))
                {
                    throw new InvalidOperationException("PostgreSQL column metadata name '" + columnName + "' is not a valid supported identifier.");
                }

                string dataType = ReadRequiredString(reader, 1);
                string udtName = ReadRequiredString(reader, 2);
                bool required = ReadRequiredBoolean(reader, 3);
                int? precision = ReadNullableInt(reader, 4);
                int? scale = ReadNullableInt(reader, 5);
                int? dateTimePrecision = ReadNullableInt(reader, 6);
                FieldType fieldType = PostgreSqlTypeMap.ToFieldType(dataType, udtName, precision, scale);
                if (fieldType == FieldType.DateTimeUtc && dateTimePrecision.HasValue && (dateTimePrecision.Value < 0 || dateTimePrecision.Value > 6))
                {
                    throw new NotSupportedException("PostgreSQL column '" + columnName + "' has unsupported timestamp precision " + dateTimePrecision.Value.ToString(CultureInfo.InvariantCulture) + ".");
                }

                FieldSchema field = new FieldSchema(columnName, fieldType, required, fieldType == FieldType.Decimal ? scale : null);
                columns.Add(new PostgreSqlColumn(field, udtName, precision, scale, dateTimePrecision));
            }

            if (columns.Count == 0)
            {
                throw new InvalidOperationException("The PostgreSQL table '" + schemaName + "." + tableName + "' does not exist or has no columns.");
            }

            return columns;
        }

        internal static PostgreSqlColumn RequireKeyColumn(List<PostgreSqlColumn> columns, string keyColumnName, string role)
        {
            for (int i = 0; i < columns.Count; i++)
            {
                if (string.Equals(columns[i].Schema.Name, keyColumnName, StringComparison.Ordinal))
                {
                    FieldType keyType = columns[i].Schema.Type;
                    if (keyType == FieldType.Json || keyType == FieldType.Boolean)
                    {
                        throw new InvalidOperationException("The PostgreSQL " + role + " key column '" + keyColumnName + "' has unsupported key type '" + keyType + "'.");
                    }

                    return columns[i];
                }
            }

            throw new InvalidOperationException("The PostgreSQL " + role + " key column '" + keyColumnName + "' was not found in the discovered table.");
        }

        internal static List<FieldSchema> ToFields(List<PostgreSqlColumn> columns)
        {
            List<FieldSchema> fields = new List<FieldSchema>(columns.Count);
            for (int i = 0; i < columns.Count; i++)
            {
                fields.Add(columns[i].Schema);
            }

            return fields;
        }

        private static void AddTextParameter(DbCommand command, string parameterName, string value)
        {
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = parameterName;
            parameter.Value = value;
            if (parameter is NpgsqlParameter npgsqlParameter)
            {
                npgsqlParameter.DataTypeName = "text";
            }

            command.Parameters.Add(parameter);
        }

        private static void ConfigureParameter(DbParameter parameter, string nativeType)
        {
            if (parameter is NpgsqlParameter npgsqlParameter)
            {
                npgsqlParameter.DataTypeName = nativeType;
            }
        }

        private static int? ReadNullableInt(DbDataReader reader, int ordinal)
        {
            if (reader.IsDBNull(ordinal))
            {
                return null;
            }

            return Convert.ToInt32(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }

        private static bool ReadRequiredBoolean(DbDataReader reader, int ordinal)
        {
            if (reader.IsDBNull(ordinal))
            {
                throw new InvalidOperationException("PostgreSQL column metadata is missing the nullability flag.");
            }

            string? converted = Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
            string value = converted == null ? string.Empty : converted;

            if (string.Equals(value, "YES", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (string.Equals(value, "NO", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            throw new InvalidOperationException("PostgreSQL column metadata has an invalid nullability flag.");
        }

        private static string ReadRequiredString(DbDataReader reader, int ordinal)
        {
            if (reader.IsDBNull(ordinal))
            {
                throw new InvalidOperationException("PostgreSQL column metadata is missing a required value.");
            }

            string? value = Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
            return value == null ? string.Empty : value;
        }
    }
}
