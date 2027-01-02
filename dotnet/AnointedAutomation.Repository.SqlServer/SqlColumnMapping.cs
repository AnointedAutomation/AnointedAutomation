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

}
