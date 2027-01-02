// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;


namespace AnointedAutomation.Repository.SqlServer
{
    /// <summary>
    /// Maps an entity class to a SQL Server table. Table defaults to the class name in the <c>dbo</c> schema.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public sealed class SqlTableAttribute : Attribute
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SqlTableAttribute"/> class.
        /// </summary>
        public SqlTableAttribute() { }

        /// <summary>
        /// Maps the entity to a table.
        /// </summary>
        /// <param name="name">The table name.</param>
        public SqlTableAttribute(string name) => Name = name;

        /// <summary>
        /// The table name. Defaults to the entity class name when null.
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// The schema name. Defaults to <c>dbo</c> when null.
        /// </summary>
        public string? Schema { get; set; }
    }

}
