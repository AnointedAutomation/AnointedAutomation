// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using AnointedAutomation.Reporting;
using Xunit;

namespace AnointedAutomation.Reporting.Tests
{

    /// <summary>
    /// Tests for the README quick-start example.
    /// </summary>
    public class ReadmeExampleTests
    {
        /// <summary>
        /// The README quick-start example compiles as written and runs: grouping, aggregation, culture
        /// formatting and RFC 4180 CSV output.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>
            {
                new Dictionary<string, object?> { ["department"] = "Sales", ["amount"] = 100m },
                new Dictionary<string, object?> { ["department"] = "Sales", ["amount"] = 200m },
                new Dictionary<string, object?> { ["department"] = "Engineering", ["amount"] = 50m },
            };

            ReportDefinition definition = new ReportDefinition(
                new string[] { "department" },
                new ReportColumn[]
                {
                    ReportColumn.Key("department", "Department"),
                    ReportColumn.Aggregate("Total", AggregateKind.Sum, "amount"),
                    ReportColumn.Aggregate("Average", AggregateKind.Average, "amount"),
                });

            ReportTable table = ReportBuilder.Build(definition, rows);

            ReportFormatter formatter = new ReportFormatter(CultureInfo.InvariantCulture, new Dictionary<string, string>());
            using StringWriter writer = new StringWriter();
            CsvTableWriter.Write(table, formatter, writer);
            string csv = writer.ToString();

            Assert.True(csv.Length > 0);
            Assert.Contains("Department", csv);
            Assert.Contains("Sales", csv);
            Assert.Contains("Engineering", csv);
            Assert.Contains("\r\n", csv);
        }
    }
}
