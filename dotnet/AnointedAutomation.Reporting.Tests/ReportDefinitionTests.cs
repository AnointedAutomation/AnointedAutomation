// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AnointedAutomation.Reporting;
using Xunit;

namespace AnointedAutomation.Reporting.Tests
{

    /// <summary>
    /// Tests for column and definition validation.
    /// </summary>
    public class ReportDefinitionTests
    {

        /// <summary>
        /// A Count column with a null field is allowed and counts rows.
        /// </summary>
        [Fact]
        public void Column_CountWithNullField_IsAllowed()
        {
            ReportColumn column = ReportColumn.Aggregate("Count", AggregateKind.Count, null);

            Assert.Equal("Count", column.Header);
            Assert.Null(column.Field);
            Assert.Equal(AggregateKind.Count, column.Kind);
            Assert.False(column.IsKey);
        }

        /// <summary>
        /// A Key column carries its field and header and counts as a key.
        /// </summary>
        [Fact]
        public void Column_Key_CarriesFieldAndHeader()
        {
            ReportColumn column = ReportColumn.Key("category", "Category");

            Assert.Equal("Category", column.Header);
            Assert.Equal("category", column.Field);
            Assert.Equal(AggregateKind.Count, column.Kind);
            Assert.True(column.IsKey);
        }

        /// <summary>
        /// An aggregate other than Count with a null field throws.
        /// </summary>
        [Fact]
        public void Column_NonCountWithNullField_Throws()
        {
            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => ReportColumn.Aggregate("Total", AggregateKind.Sum, null));

            Assert.Contains("requires a field", ex.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Mutating the caller's groupBy and columns lists after construction does not change the definition.
        /// </summary>
        [Fact]
        public void Definition_CallerMutatesListsAfterConstruction_DefinitionKeepsSnapshot()
        {
            List<string> groupBy = new List<string> { "category" };
            List<ReportColumn> columns = new List<ReportColumn>
            {
                ReportColumn.Key("category", "Category"),
                ReportColumn.Aggregate("Total", AggregateKind.Sum, "amount"),
            };

            ReportDefinition definition = new ReportDefinition(groupBy, columns);
            groupBy.Clear();
            groupBy.Add("region");
            columns.Clear();
            columns.Add(ReportColumn.Key("region", "Region"));

            Assert.Single(definition.GroupBy);
            Assert.Equal("category", definition.GroupBy[0]);
            Assert.Equal(2, definition.Columns.Count);
            Assert.Equal("Category", definition.Columns[0].Header);
            Assert.Equal("Total", definition.Columns[1].Header);
        }

        /// <summary>
        /// Duplicate headers throw.
        /// </summary>
        [Fact]
        public void Definition_DuplicateHeaders_Throws()
        {
            ReportColumn[] columns = new ReportColumn[]
            {
                ReportColumn.Aggregate("Total", AggregateKind.Sum, "amount"),
                ReportColumn.Aggregate("Total", AggregateKind.Count, "amount"),
            };

            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => new ReportDefinition(new string[] { "category" }, columns));

            Assert.Contains("Duplicate column header", ex.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// A Key column whose field is not in groupBy throws.
        /// </summary>
        [Fact]
        public void Definition_KeyNotInGroupBy_Throws()
        {
            ReportColumn[] columns = new ReportColumn[]
            {
                ReportColumn.Key("missing", "Missing"),
            };

            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => new ReportDefinition(new string[] { "category" }, columns));

            Assert.Contains("groupBy", ex.Message, StringComparison.Ordinal);
        }
    }
}
