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
    /// Tests for <see cref="ReportBuilder"/> over grouped, aggregated rows.
    /// </summary>
    public class ReportBuilderTests
    {

        /// <summary>
        /// All five aggregates are computed per group, with count rows and decimal sum/min/max/average.
        /// </summary>
        [Fact]
        public void Build_AllAggregates_PerGroup()
        {
            ReportDefinition definition = new ReportDefinition(
                new string[] { "department" },
                new ReportColumn[]
                {
                    ReportColumn.Key("department", "Department"),
                    ReportColumn.Aggregate("Count", AggregateKind.Count, null),
                    ReportColumn.Aggregate("Total", AggregateKind.Sum, "amount"),
                    ReportColumn.Aggregate("Minimum", AggregateKind.Min, "amount"),
                    ReportColumn.Aggregate("Maximum", AggregateKind.Max, "amount"),
                    ReportColumn.Aggregate("Average", AggregateKind.Average, "amount"),
                });

            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>
            {
                new Dictionary<string, object?> { ["department"] = "Sales", ["amount"] = 10m },
                new Dictionary<string, object?> { ["department"] = "Sales", ["amount"] = 20m },
                new Dictionary<string, object?> { ["department"] = "Sales", ["amount"] = 30m },
                new Dictionary<string, object?> { ["department"] = "Engineering", ["amount"] = 5m },
            };

            ReportTable table = ReportBuilder.Build(definition, rows);

            Assert.Equal(2, table.Rows.Count);
            Assert.Equal("Sales", table.Rows[0][0]);
            Assert.Equal(3, table.Rows[0][1]);
            Assert.Equal(60m, table.Rows[0][2]);
            Assert.Equal(10m, table.Rows[0][3]);
            Assert.Equal(30m, table.Rows[0][4]);
            Assert.Equal(20m, table.Rows[0][5]);

            Assert.Equal("Engineering", table.Rows[1][0]);
            Assert.Equal(1, table.Rows[1][1]);
            Assert.Equal(5m, table.Rows[1][2]);
            Assert.Equal(5m, table.Rows[1][3]);
            Assert.Equal(5m, table.Rows[1][4]);
            Assert.Equal(5m, table.Rows[1][5]);
        }

        /// <summary>
        /// All-null values produce a null cell for every aggregate and a row count for Count.
        /// </summary>
        [Fact]
        public void Build_AllNullValues_CellIsNullCountIsRows()
        {
            ReportDefinition definition = new ReportDefinition(
                new string[] { "category" },
                new ReportColumn[]
                {
                    ReportColumn.Key("category", "Category"),
                    ReportColumn.Aggregate("Count", AggregateKind.Count, null),
                    ReportColumn.Aggregate("Total", AggregateKind.Sum, "amount"),
                });

            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>
            {
                new Dictionary<string, object?> { ["category"] = "A", ["amount"] = null },
                new Dictionary<string, object?> { ["category"] = "A", ["amount"] = null },
            };

            ReportTable table = ReportBuilder.Build(definition, rows);

            Assert.Single(table.Rows);
            Assert.Equal("A", table.Rows[0][0]);
            Assert.Equal(2, table.Rows[0][1]);
            Assert.Null(table.Rows[0][2]);
        }

        /// <summary>
        /// Columns appear in the requested order, not field order.
        /// </summary>
        [Fact]
        public void Build_ColumnOrder_AsRequested()
        {
            ReportDefinition definition = new ReportDefinition(
                new string[] { "category" },
                new ReportColumn[]
                {
                    ReportColumn.Aggregate("Total", AggregateKind.Sum, "amount"),
                    ReportColumn.Key("category", "Category"),
                    ReportColumn.Aggregate("Count", AggregateKind.Count, null),
                });

            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>
            {
                new Dictionary<string, object?> { ["category"] = "A", ["amount"] = 10m },
            };

            ReportTable table = ReportBuilder.Build(definition, rows);

            Assert.Equal("Total", table.Headers[0]);
            Assert.Equal("Category", table.Headers[1]);
            Assert.Equal("Count", table.Headers[2]);
            Assert.Equal(10m, table.Rows[0][0]);
            Assert.Equal("A", table.Rows[0][1]);
            Assert.Equal(1, table.Rows[0][2]);
        }

        /// <summary>
        /// A double value is not a valid numeric aggregate input and throws with row index and field.
        /// </summary>
        [Fact]
        public void Build_DoubleValue_ThrowsWithRowAndField()
        {
            ReportDefinition definition = new ReportDefinition(
                new string[] { "category" },
                new ReportColumn[]
                {
                    ReportColumn.Key("category", "Category"),
                    ReportColumn.Aggregate("Total", AggregateKind.Sum, "amount"),
                });

            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>
            {
                new Dictionary<string, object?> { ["category"] = "A", ["amount"] = 1.5 },
            };

            ReportException ex = Assert.Throws<ReportException>(
                () => ReportBuilder.Build(definition, rows));

            Assert.Equal(0, ex.Row);
            Assert.Equal("amount", ex.Field);
        }

        /// <summary>
        /// Empty input produces zero rows while keeping the headers.
        /// </summary>
        [Fact]
        public void Build_EmptyInput_NoRows()
        {
            ReportDefinition definition = new ReportDefinition(
                new string[] { "category" },
                new ReportColumn[]
                {
                    ReportColumn.Key("category", "Category"),
                    ReportColumn.Aggregate("Total", AggregateKind.Sum, "amount"),
                });

            ReportTable table = ReportBuilder.Build(definition, new List<IReadOnlyDictionary<string, object?>>());

            Assert.Equal(2, table.Headers.Count);
            Assert.Empty(table.Rows);
        }

        /// <summary>
        /// A null group key forms its own group and appears in first-appearance order.
        /// </summary>
        [Fact]
        public void Build_NullGroupKey_OwnGroup()
        {
            ReportDefinition definition = new ReportDefinition(
                new string[] { "category" },
                new ReportColumn[]
                {
                    ReportColumn.Key("category", "Category"),
                    ReportColumn.Aggregate("Count", AggregateKind.Count, null),
                });

            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>
            {
                new Dictionary<string, object?> { ["category"] = "A", ["amount"] = 1m },
                new Dictionary<string, object?> { ["category"] = null, ["amount"] = 2m },
                new Dictionary<string, object?> { ["category"] = "A", ["amount"] = 3m },
                new Dictionary<string, object?> { ["category"] = null, ["amount"] = 4m },
            };

            ReportTable table = ReportBuilder.Build(definition, rows);

            Assert.Equal(2, table.Rows.Count);
            Assert.Equal("A", table.Rows[0][0]);
            Assert.Equal(2, table.Rows[0][1]);
            Assert.Null(table.Rows[1][0]);
            Assert.Equal(2, table.Rows[1][1]);
        }

        /// <summary>
        /// A null row throws at the boundary naming the row index.
        /// </summary>
        [Fact]
        public void Build_NullRow_ThrowsWithIndex()
        {
            ReportDefinition definition = new ReportDefinition(
                new string[] { "category" },
                new ReportColumn[]
                {
                    ReportColumn.Key("category", "Category"),
                });

            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>
            {
                new Dictionary<string, object?> { ["category"] = "A" },
                null!,
            };

            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => ReportBuilder.Build(definition, rows));

            Assert.Equal("rows", ex.ParamName);
            Assert.Contains("Row 1", ex.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Decimal addition is exact: 0.1 + 0.2 equals 0.3, with no floating-point error.
        /// </summary>
        [Fact]
        public void Build_SumOfDecimals_Exact()
        {
            ReportDefinition definition = new ReportDefinition(
                new string[] { "category" },
                new ReportColumn[]
                {
                    ReportColumn.Key("category", "Category"),
                    ReportColumn.Aggregate("Total", AggregateKind.Sum, "amount"),
                });

            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>
            {
                new Dictionary<string, object?> { ["category"] = "A", ["amount"] = 0.1m },
                new Dictionary<string, object?> { ["category"] = "A", ["amount"] = 0.2m },
            };

            ReportTable table = ReportBuilder.Build(definition, rows);

            Assert.Single(table.Rows);
            Assert.Equal("A", table.Rows[0][0]);
            Assert.Equal(0.3m, table.Rows[0][1]);
        }
    }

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
