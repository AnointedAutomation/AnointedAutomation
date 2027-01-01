// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using AnointedAutomation.Repository.SqlServer;
using Xunit;

namespace AnointedAutomation.Repository.SqlServer.Tests
{
    /// <summary>
    /// Covers <see cref="SqlEntityModel{T}"/>: default keys, custom tables and columns, composite keys, identity
    /// detection and the validation rules that prevent ambiguous or duplicate concurrency mappings.
    /// </summary>
    public class SqlEntityModelTests
    {
        /// <summary>
        /// Proves a property named Id becomes the default single-column key, so plain entities work without an
        /// attribute and the key is usable by every repository operation.
        /// </summary>
        [Fact]
        public void DefaultId_IsSelectedAsPrimaryKey()
        {
            SqlEntityModel<ModelWidget> model = SqlEntityModel<ModelWidget>.Get();

            Assert.Single(model.KeyColumns);
            Assert.True(model.KeyColumns[0].IsKey);
            Assert.Equal("Id", model.KeyColumns[0].ColumnName);
            Assert.Equal("Id", model.KeyColumns[0].Property.Name);
        }

        /// <summary>
        /// Proves a default Id key is marked on the existing mapping rather than duplicating a column, so the
        /// property is both writable and the key when the caller supplies its value.
        /// </summary>
        [Fact]
        public void DefaultId_IsWritableAndKey()
        {
            SqlEntityModel<ModelWidget> model = SqlEntityModel<ModelWidget>.Get();
            SqlColumnMapping id = model.KeyColumns[0];

            Assert.True(id.IsKey);
            Assert.True(id.IsWritable);
        }

        /// <summary>Proves the default table name is the class name in the dbo schema and is fully quoted.</summary>
        [Fact]
        public void DefaultTable_IsClassNameInDbo()
        {
            Assert.Equal("[dbo].[ModelWidget]", SqlEntityModel<ModelWidget>.Get().TableName);
        }

        /// <summary>Proves a property cannot be both identity and rowversion, since the server generates and guards the value differently.</summary>
        [Fact]
        public void IdentityAndRowversionOnOneProperty_Throw()
        {
            Assert.Throws<InvalidOperationException>(() => SqlEntityModel<IdentityAndRowversionEntity>.Get());
        }

        /// <summary>Proves a type without Id and without a SqlKey is refused instead of silently using no key.</summary>
        [Fact]
        public void MissingKey_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => SqlEntityModel<NoKeyEntity>.Get());
        }

        /// <summary>Proves a SqlColumn attribute changes the database column name without changing the property.</summary>
        [Fact]
        public void SqlColumn_RenamesColumn()
        {
            SqlEntityModel<RenamedColumns> model = SqlEntityModel<RenamedColumns>.Get();

            Assert.Contains(model.Columns, column => string.Equals(column.ColumnName, "display_name", StringComparison.Ordinal) && string.Equals(column.Property.Name, "DisplayName", StringComparison.Ordinal));
            Assert.Contains(model.Columns, column => string.Equals(column.ColumnName, "Amount", StringComparison.Ordinal) && string.Equals(column.Property.Name, "Amount", StringComparison.Ordinal));
        }

        /// <summary>Proves a SqlIdentity property is reported as the identity column and is not writable.</summary>
        [Fact]
        public void SqlIdentity_IsReportedAsIdentityColumn()
        {
            SqlEntityModel<IdentityEntity> model = SqlEntityModel<IdentityEntity>.Get();

            Assert.NotNull(model.IdentityColumn);
            Assert.Equal("Id", model.IdentityColumn.ColumnName);
            Assert.True(model.IdentityColumn.IsIdentity);
            Assert.False(model.IdentityColumn.IsWritable);
            Assert.Null(model.RowversionColumn);
        }

        /// <summary>
        /// Proves every property marked SqlKey is part of the primary key, in declaration order, so a composite key
        /// is queried and updated with all its columns.
        /// </summary>
        [Fact]
        public void SqlKeyProperties_FormCompositeKeyInDeclarationOrder()
        {
            SqlEntityModel<CompositeKeyEntity> model = SqlEntityModel<CompositeKeyEntity>.Get();

            Assert.Equal(2, model.KeyColumns.Count);
            Assert.Equal(new[] { "Number", "TenantId" }, model.KeyColumns.Select(column => column.ColumnName).ToArray());
            Assert.All(model.KeyColumns, column => Assert.True(column.IsKey));
        }

        /// <summary>Proves a SqlRowversion property is reported as the single concurrency token and is not writable.</summary>
        [Fact]
        public void SqlRowversion_IsReportedAsRowversionColumn()
        {
            SqlEntityModel<RowversionEntity> model = SqlEntityModel<RowversionEntity>.Get();

            Assert.NotNull(model.RowversionColumn);
            Assert.Equal("RowVersion", model.RowversionColumn.ColumnName);
            Assert.True(model.RowversionColumn.IsRowversion);
            Assert.False(model.RowversionColumn.IsWritable);
            Assert.Null(model.IdentityColumn);
        }

        /// <summary>
        /// Proves an empty table name in a SqlTable attribute falls back to the class name in dbo, so a missing name
        /// cannot produce a malformed table reference.
        /// </summary>
        [Fact]
        public void SqlTable_EmptyName_UsesClassName()
        {
            Assert.Equal("[dbo].[DefaultNamedTable]", SqlEntityModel<DefaultNamedTable>.Get().TableName);
        }

        /// <summary>
        /// Proves a SqlTable attribute renames the table and selects the schema, and that the result is quoted as
        /// two delimited identifiers so reserved names or spaces in the name are safe.
        /// </summary>
        [Fact]
        public void SqlTable_RenamesTableAndSchema()
        {
            Assert.Equal("[sales].[Order Details]", SqlEntityModel<ReservedTable>.Get().TableName);
        }

        /// <summary>Proves a type with two identity columns is refused, because the insert can only return one generated value.</summary>
        [Fact]
        public void TwoIdentityColumns_Throw()
        {
            Assert.Throws<InvalidOperationException>(() => SqlEntityModel<TwoIdentitiesEntity>.Get());
        }

        /// <summary>Proves a type with two rowversion columns is refused, because a single UPDATE can only guard one token.</summary>
        [Fact]
        public void TwoRowversionColumns_Throw()
        {
            Assert.Throws<InvalidOperationException>(() => SqlEntityModel<TwoRowversionsEntity>.Get());
        }

        internal sealed class CompositeKeyEntity
        {
            [SqlKey]
            public int Number { get; set; }

            [SqlKey]
            public int TenantId { get; set; }

            public string Value { get; set; } = string.Empty;
        }

        [SqlTable("")]
        internal sealed class DefaultNamedTable
        {
            public int Id { get; set; }

            public string Name { get; set; } = string.Empty;
        }

        internal sealed class IdentityAndRowversionEntity
        {
            [SqlIdentity]
            [SqlRowversion]
            public int Id { get; set; }

            public string Name { get; set; } = string.Empty;
        }

        internal sealed class IdentityEntity
        {
            [SqlIdentity]
            public int Id { get; set; }

            public string Name { get; set; } = string.Empty;
        }

        internal sealed class ModelWidget
        {
            public int Id { get; set; }

            public string Name { get; set; } = string.Empty;
        }

        internal sealed class NoKeyEntity
        {
            public string Name { get; set; } = string.Empty;
        }

        internal sealed class RenamedColumns
        {
            [SqlKey]
            public decimal Amount { get; set; }

            [SqlColumn("display_name")]
            public string DisplayName { get; set; } = string.Empty;
        }

        [SqlTable("Order Details", Schema = "sales")]
        internal sealed class ReservedTable
        {
            public int Id { get; set; }

            public string Name { get; set; } = string.Empty;
        }

        internal sealed class RowversionEntity
        {
            public int Id { get; set; }

            public string Name { get; set; } = string.Empty;

            [SqlRowversion]
            public byte[] RowVersion { get; set; } = Array.Empty<byte>();
        }

        internal sealed class TwoIdentitiesEntity
        {
            [SqlIdentity]
            public int First { get; set; }

            [SqlIdentity]
            public int Second { get; set; }
        }

        internal sealed class TwoRowversionsEntity
        {
            [SqlRowversion]
            public byte[] First { get; set; } = Array.Empty<byte>();

            public int Id { get; set; }

            [SqlRowversion]
            public byte[] Second { get; set; } = Array.Empty<byte>();
        }
    }
}