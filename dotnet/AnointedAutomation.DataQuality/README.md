# AnointedAutomation.DataQuality

Jesus is King ✝️

Pure, in-memory data quality for text records: ordered normalizers (trim, case, whitespace collapse), field checks (required, decimal range, regex format with a match timeout) and duplicate grouping over composite keys. Input rows are never mutated or deleted.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.DataQuality.svg)](https://www.nuget.org/packages/AnointedAutomation.DataQuality) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.DataQuality.svg)](https://www.nuget.org/packages/AnointedAutomation.DataQuality)

## Installation

```bash
dotnet add package AnointedAutomation.DataQuality
```

- Target framework: `net10.0`
- Dependencies: AnointedAutomation.Logging

## Quick start

```csharp
using System;
using System.Collections.Generic;
using AnointedAutomation.DataQuality;

NormalizationPlan plan = new NormalizationPlan(
    new Dictionary<string, IReadOnlyList<INormalizer>>
    {
        ["name"] = new INormalizer[]
        {
            new TrimNormalizer(),
            new WhitespaceCollapseNormalizer(),
            new CaseNormalizer(CaseMode.Lower),
        },
        ["email"] = new INormalizer[]
        {
            new TrimNormalizer(),
            new CaseNormalizer(CaseMode.Lower),
        },
    });

IReadOnlyList<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>>
{
    new Dictionary<string, string?>
    {
        ["name"] = "  Alice  ",
        ["email"] = " ALICE@Example.Com ",
    },
    new Dictionary<string, string?>
    {
        ["name"] = "  Bob  ",
        ["email"] = "bob@example.com",
    },
};

IReadOnlyList<IReadOnlyDictionary<string, string?>> normalized = DataQualityEngine.Normalize(rows, plan);
// normalized[0]["name"] is "alice"
// normalized[0]["email"] is "alice@example.com"

IReadOnlyList<QualityFinding> findings = DataQualityEngine.Check(normalized,
    new IFieldCheck[]
    {
        new RequiredCheck("name"),
        new DecimalRangeCheck("amount", 0m, 100m),
        new RegexCheck("email", @"^[^@\s]+@[^@\s]+\.[^@\s]+$"),
    });
// no findings: both names are present, amount is missing (null passes the range check), both emails match

DuplicateReport duplicates = DataQualityEngine.FindDuplicates(normalized,
    new string[] { "email" });
// no duplicate groups: both emails are distinct
```

## API overview

Namespace: `AnointedAutomation.DataQuality`.

| Type | Kind | Purpose |
|------|------|---------|
| `INormalizer` | interface | Transforms one field value; `Normalize(string?)` leaves null as null. |
| `TrimNormalizer` | sealed class | Removes leading and trailing whitespace. Name: `trim`. |
| `CaseNormalizer` | sealed class | Changes letter case with the invariant culture. Name: `upper` or `lower`. |
| `WhitespaceCollapseNormalizer` | sealed class | Trims and collapses each internal whitespace run to one space. Name: `whitespace-collapse`. |
| `CaseMode` | enum | `Unknown`, `Upper`, `Lower`; only `Upper` and `Lower` are accepted. |
| `NormalizationPlan` | sealed class | Per-field normalizers in plan order; `Normalize(string field, string? value)` applies that field's normalizers. |
| `IFieldCheck` | interface | Exposes `RuleId`, `Field` and `Check(string?)`, which returns a failure code or null. |
| `RequiredCheck` | sealed class | Fails null, empty or whitespace with code `missing`. Rule id: `required`. |
| `DecimalRangeCheck` | sealed class | Fails with `not-a-number` or `out-of-range` against inclusive bounds; null passes. Rule id: `decimal-range`. |
| `RegexCheck` | sealed class | Compiles one regex with `RegexOptions.CultureInvariant` and a 100 ms timeout; null passes. Code `format-mismatch` or `check-timeout`. Rule id: `regex`. |
| `DataQualityEngine` | static class | `Normalize`, `Check` and `FindDuplicates` over a list of text records. |
| `QualityFinding` | sealed class | One check result: `Row` (0-based), `Field`, `RuleId` and `Code`. |
| `DuplicateGroup` | sealed class | `KeyValues` and 0-based `Rows` that share one composite key. |
| `DuplicateReport` | sealed class | `Groups`, `BlankKeyRows`, `TotalRows` and `DistinctKeyCount`. |

## Failure behavior

Caller programming errors throw at the public boundary:

| Exception | When |
|-----------|------|
| `ArgumentNullException` | A constructor or method gets a null argument it requires (a field name, a key field list, a pattern, a normalizer list, a rows list, a checks list). |
| `ArgumentException` | `CaseNormalizer` gets a case mode that is not `Upper` or `Lower`; `DecimalRangeCheck` gets a minimum greater than its maximum; `FindDuplicates` gets an empty key field list or a blank key field name; a row is null (the message names the 0-based row index); a check is null (the message names the index). |
| `RegexParseException` | `RegexCheck` gets an invalid regular expression pattern (a subclass of `ArgumentException`). |
| `ArgumentOutOfRangeException` | `QualityFinding` gets a negative row, or a duplicate result gets a negative row index. |

Problems in caller data are returned as findings, never thrown. A field missing from a row's dictionary is treated as null, and findings are ordered by row, then check order.

A `RegexCheck` match timeout is logged at Warning (through `AnointedAutomation.Logging.LogMessage`) with `ruleId` and `field`, and reported as finding code `check-timeout`. The field value is never logged. The check does not throw or fall back to a match.

Duplicate detection uses a composite of the key fields with ordinal comparison on the values it is given. Rows with any blank key (null, empty or whitespace) are excluded from grouping and listed in `BlankKeyRows`; only groups of two or more rows are returned. Input rows are never mutated or deleted: `Normalize` returns new dictionaries and `FindDuplicates` only reports rows.

## Release notes

### 1.0.0

Initial release. Trim, case and whitespace-collapse normalizers; per-field `NormalizationPlan`; required, decimal range and regex field checks with stable codes; static data quality engine with `Normalize`, `Check` and `FindDuplicates`; duplicate groups over composite keys with blank-key reporting.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
