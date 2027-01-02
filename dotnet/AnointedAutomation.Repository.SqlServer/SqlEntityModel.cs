// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Reflection;

namespace AnointedAutomation.Repository.SqlServer
{
    /// <summary>
    /// Describes one mapped column of an entity.
    /// </summary>
    public sealed class SqlColumnMapping
    {
        internal SqlColumnMapping(string columnName, PropertyInfo property, bool isKey, bool isRowversion, bool isIdentity)
        {
            ColumnName = columnName;
            Property = property;
            IsKey = isKey;
            IsRowversion = isRowversion;
            IsIdentity = isIdentity;
        }

        /// <summary>
        /// The database column name.
        /// </summary>
        public string ColumnName { get; }

        /// <summary>
        /// True if this column is a server-generated identity.
        /// </summary>
        public bool IsIdentity { get; }

        /// <summary>
        /// True if this column is part of the primary key.
        /// </summary>
        public bool IsKey { get; internal set; }

        /// <summary>
        /// True if this column is the rowversion/timestamp concurrency token.
        /// </summary>
        public bool IsRowversion { get; }

        /// <summary>
        /// True if the column value may be written (not identity and not rowversion).
        /// </summary>
        public bool IsWritable => !IsIdentity && !IsRowversion;

        /// <summary>
        /// The entity property.
        /// </summary>
        public PropertyInfo Property { get; }
    }

    /// <summary>
    /// Cached reflection model for an entity type, built once per type.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public sealed class SqlEntityModel<T> where T : class
    {
        private static readonly Lazy<SqlEntityModel<T>> Instance = new Lazy<SqlEntityModel<T>>(() => new SqlEntityModel<T>());

        private SqlEntityModel()
        {
            Type type = typeof(T);

            SqlTableAttribute? table = type.GetCustomAttribute<SqlTableAttribute>(inherit: true);
            string schema = table == null || table.Schema == null ? "dbo" : table.Schema;
            string name = table == null || string.IsNullOrWhiteSpace(table.Name) ? type.Name : table.Name;
            TableName = SqlServerIdentifier.QuoteSchemaObject(schema, name);

            List<SqlColumnMapping> columns = new List<SqlColumnMapping>();
            List<SqlColumnMapping> keys = new List<SqlColumnMapping>();
            SqlColumnMapping? rowversion = null;
            SqlColumnMapping? identity = null;

            foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!property.CanRead || !property.CanWrite)
                {
                    continue;
                }

                MapProperty(property, columns, keys, ref rowversion, ref identity);
            }

            if (columns.Count == 0)
            {
                throw new InvalidOperationException($"Entity type '{type.FullName}' has no writable public properties to map to SQL Server columns.");
            }

            if (keys.Count == 0)
            {
                AddDefaultIdKey(type, columns, keys);
            }

            Columns = columns;
            KeyColumns = keys;
            RowversionColumn = rowversion;
            IdentityColumn = identity;
        }

        /// <summary>
        /// All mapped columns, in property declaration order.
        /// </summary>
        public IReadOnlyList<SqlColumnMapping> Columns { get; }

        /// <summary>
        /// The identity column, or null when none is mapped.
        /// </summary>
        public SqlColumnMapping? IdentityColumn { get; }

        /// <summary>
        /// The primary-key columns, in declaration order. At least one.
        /// </summary>
        public IReadOnlyList<SqlColumnMapping> KeyColumns { get; }

        /// <summary>
        /// The rowversion column, or null when none is mapped.
        /// </summary>
        public SqlColumnMapping? RowversionColumn { get; }

        /// <summary>
        /// The schema-qualified table name, already quoted.
        /// </summary>
        public string TableName { get; }

        /// <summary>
        /// Gets the cached model for <typeparamref name="T"/>.
        /// </summary>
        public static SqlEntityModel<T> Get() => Instance.Value;

        private static void AddDefaultIdKey(Type type, List<SqlColumnMapping> columns, List<SqlColumnMapping> keys)
        {
            PropertyInfo? idProperty = type.GetProperty("Id", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (idProperty != null && idProperty.CanRead && idProperty.CanWrite)
            {
                SqlColumnMapping? idMapping = columns.Find(mapping => ReferenceEquals(mapping.Property, idProperty));
                if (idMapping == null)
                {
                    throw new InvalidOperationException(
                        $"Entity type '{type.FullName}' has an 'Id' property that cannot be read and written.");
                }

                idMapping.IsKey = true;
                keys.Add(idMapping);
                return;
            }

            throw new InvalidOperationException(
                $"Entity type '{type.FullName}' has no primary key. Mark a property with [SqlKey] or name it 'Id'.");
        }

        private static string DescribeOwner(PropertyInfo property)
        {
            Type? declaringType = property.DeclaringType;
            if (declaringType == null)
            {
                return property.Name;
            }

            return declaringType.FullName + "." + property.Name;
        }

        private static void MapProperty(PropertyInfo property, List<SqlColumnMapping> columns, List<SqlColumnMapping> keys, ref SqlColumnMapping? rowversion, ref SqlColumnMapping? identity)
        {
            string owner = DescribeOwner(property);
            SqlColumnAttribute? columnAttr = property.GetCustomAttribute<SqlColumnAttribute>(inherit: true);
            SqlKeyAttribute? keyAttr = property.GetCustomAttribute<SqlKeyAttribute>(inherit: true);
            SqlRowversionAttribute? rowversionAttr = property.GetCustomAttribute<SqlRowversionAttribute>(inherit: true);
            SqlIdentityAttribute? identityAttr = property.GetCustomAttribute<SqlIdentityAttribute>(inherit: true);

            string columnName = columnAttr == null || string.IsNullOrWhiteSpace(columnAttr.Name) ? property.Name : columnAttr.Name;
            bool isKey = keyAttr != null;
            bool isRowversion = rowversionAttr != null;
            bool isIdentity = identityAttr != null;

            SqlColumnMapping mapping = new SqlColumnMapping(columnName, property, isKey, isRowversion, isIdentity);
            columns.Add(mapping);

            if (isKey)
            {
                keys.Add(mapping);
            }

            if (isRowversion)
            {
                if (rowversion != null)
                {
                    throw new InvalidOperationException(
                        $"Entity type '{owner}' has more than one [SqlRowversion] column. Mark only one.");
                }

                rowversion = mapping;
            }

            if (isIdentity)
            {
                if (identity != null)
                {
                    throw new InvalidOperationException(
                        $"Entity type '{owner}' has more than one [SqlIdentity] column. Mark only one.");
                }

                identity = mapping;
            }

            if (isRowversion && isIdentity)
            {
                throw new InvalidOperationException(
                    $"Column '{mapping.ColumnName}' on entity type '{owner}' cannot be both a rowversion and an identity column.");
            }
        }

    }
}
