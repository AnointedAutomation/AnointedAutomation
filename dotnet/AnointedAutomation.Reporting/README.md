# AnointedAutomation.Reporting

Jesus is King ✝️

Pure, in-memory tabular reporting: group records by caller keys, compute count, sum, min, max and average in decimal, keep the requested column order, format cells with an explicit culture, and write RFC 4180 CSV to a caller TextWriter.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Reporting.svg)](https://www.nuget.org/packages/AnointedAutomation.Reporting) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Reporting.svg)](https://www.nuget.org/packages/AnointedAutomation.Reporting)

## Installation

```bash
dotnet add package AnointedAutomation.Reporting
```

- Target framework: `net10.0`
- Dependencies: none

## Quick start

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AnointedAutomation.Reporting;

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
// csv contains a header row then one row per group, with \r\n line endings
```

## API overview

Namespace: `AnointedAutomation.Reporting`.

| Type | Kind | Purpose |
|------|------|---------|
| `AggregateKind` | enum | `Count`, `Sum`, `Min`, `Max`, `Average`. |
| `ReportColumn` | sealed class | One output column: a group key (`Key`) or an aggregate (`Aggregate`). |
| `ReportDefinition` | sealed class | The group key fields and the output columns, in column order. |
| `ReportBuilder` | static class | `Build(definition, rows)` groups and aggregates in one pass. |
| `ReportTable` | sealed class | `Headers` and `Rows` of cell values (`object?`), unchanged by formatting. |
| `ReportFormatter` | sealed class | `Format(value, header)` renders a cell with an explicit culture and per-header format. |
| `CsvTableWriter` | static class | `Write(table, formatter, writer)` writes RFC 4180 CSV to a caller `TextWriter`. |
| `ReportException` | sealed class | Throws for caller programming errors, naming the row and field. |

## Failure behavior

Caller programming errors throw at the public boundary:

| Exception | When |
|-----------|------|
| `ArgumentNullException` | A constructor or method gets a null argument it requires (a field name, a header, a culture, a definition, a rows list, a formatter, a table, a writer). |
| `ArgumentException` | `ReportColumn.Aggregate` gets a kind other than `Count` with a null field; `ReportDefinition` gets duplicate headers or a `Key` column whose field is not in `groupBy`; a row is null (the message names the 0-based row index). |
| `ReportException` | A numeric aggregate encounters a value that is not `decimal`, `int` or `long` (the message names the row index and field). |

Problems in caller data are returned as findings, never thrown. Null values are skipped by `Sum`, `Min`, `Max` and `Average`; if a group has no non-null value the cell is `null` (unknown), never 0. `Count` with no field counts rows; `Count` with a field counts non-null values. Average = sum / non-null count, with no rounding. A null group key is its own group. Empty input produces zero rows. Groups appear in first-appearance order.

## CSV

`CsvTableWriter` writes a header row first, then one data row per group, with `\r\n` line endings. A field containing `,`, `"`, `\r` or `\n` is quoted, and inner quotes are doubled, per RFC 4180. The writer is not disposed.

## Release notes

### 1.0.0

Initial release. Group records by caller keys, compute count, sum, min, max and average in decimal, keep the requested column order, format cells with an explicit culture, and write RFC 4180 CSV to a caller TextWriter.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
