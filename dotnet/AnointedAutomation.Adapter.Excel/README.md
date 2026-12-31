# AnointedAutomation.Adapter.Excel

Jesus is King ✝️

Excel workbook source and target adapter for AnointedAutomation.ETL. Reads selected visible sheets or ranges as data and writes mapped rows to a worksheet, including no-host deployments.

## Installation

```bash
dotnet add package AnointedAutomation.Adapter.Excel
```

- Target framework: `net10.0`
- Dependencies: `AnointedAutomation.ETL`, `ClosedXML`

## What is inside

| Type | Purpose |
|---|---|
| `ExcelSourceAdapter` | `ISourceAdapter`: read-only `.xlsx` source with visible-sheet/range selection, schema from the header row, stable row order, leading-zero preservation, and workbook/sheet/schema fingerprint. |
| `ExcelTargetAdapter` | `ITargetAdapter`: writes rows by target key to a worksheet, creates a missing workbook or sheet, supports insert, upsert and readback by key, and does not overwrite an existing output file unless explicitly allowed. |
| `ExcelTypeMap` | Explicit cell-to-ETL type mapping, UTC timestamp formatting, decimal scale and formula-injection protection. |

## Safety and limits

- Only `.xlsx` workbooks are read or written. Macro workbooks (`.xlsm`), binary workbooks (`.xls`) and other formats are rejected with `NotSupportedException`.
- Hidden and very-hidden sheets are never read: a named hidden sheet fails and the default selection uses the first visible sheet.
- Formulas are never evaluated and external links or macros are never executed. A formula cell is read as the stored value ClosedXML loads from the file; the displayed formula text is not evaluated.
- Error cells fail the read with a clear error. Empty or duplicate header names and merged header cells are rejected as malformed headers.
- Leading zeros are preserved by storing values as text; numbers are mapped to `Integer` when integral and `Decimal` (scale 15) when fractional. Date cells are converted to UTC ISO-8601 with `yyyy-MM-ddTHH:mm:ss.fffffffZ`.
- Type inference samples at most 50 non-empty cells per column. The whole workbook is loaded in memory by ClosedXML, so very large workbooks are bounded by available memory and the maximum sheet/row limits of the `.xlsx` format.
- Formula-injection-unsafe text (starting with `=`, `+`, `-`, `@` or a tab) is written with a leading tab so spreadsheet applications treat it as literal text. The literal tab is part of the stored cell value.
- The target writes headers from mapped columns and creates missing workbooks/sheets, but performs no other DDL, no schema migration and no transactions.
- By default the target does not overwrite an existing `.xlsx` file; pass `overwriteExisting: true` to update an existing workbook. An existing file is never modified when the output collides.
- Pass `allowedRoot` to reject any path outside the selected directory. Without it the caller controls the path.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
