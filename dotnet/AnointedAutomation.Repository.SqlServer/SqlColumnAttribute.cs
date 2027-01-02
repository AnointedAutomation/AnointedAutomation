// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;


namespace AnointedAutomation.Repository.SqlServer
{

    /// <summary>
    /// Maps an entity property to a SQL Server column. Column defaults to the property name.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class SqlColumnAttribute : Attribute
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SqlColumnAttribute"/> class.
        /// </summary>
        public SqlColumnAttribute() { }

        /// <summary>
        /// Maps the property to a column.
        /// </summary>
        /// <param name="name">The column name.</param>
        public SqlColumnAttribute(string name) => Name = name;

        /// <summary>
        /// The column name. Defaults to the property name when null.
        /// </summary>
        public string? Name { get; set; }
    }

}
