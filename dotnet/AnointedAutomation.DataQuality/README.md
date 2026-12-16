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
    new TrimNormalizer(),
    new CaseNormalizer(CaseMode.Lower),
    new WhitespaceCollapseNormalizer());

DataQualityEngine engine = new DataQualityEngine(plan,
    new RequiredCheck("name"),
    new RegexCheck("email", @"^[^@\s]+@[^@\s]+\.[^@\s]+$"));

IReadOnlyDictionary<string, string?> record = new Dictionary<string, string?>
{
    ["name"] = "  Alice  ",
    ["email"] = " ALICE@Example.Com ",
};

IReadOnlyDictionary<string, string?> normalized = engine.Normalize(record);
// normalized["name"]  is "alice"
// normalized["email"] is "alice@example.com"

IReadOnlyList<QualityFinding> findings = engine.Check(normalized);
// no findings: every field is present and the email matches

DuplicateReport duplicates = engine.FindDuplicates(
    new List<IReadOnlyDictionary<string, string?>> { record, record },
    "email");
// duplicates.HasDuplicates is true; one group holds both records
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
| `NormalizationPlan` | sealed class | Runs normalizers in plan order; `Normalize(string?)` applies them all. |
| `IFieldCheck` | interface | Checks one field; `Check(string?)` returns a finding or null. |
| `RequiredCheck` | sealed class | Finds a missing or empty field. Name: `required`. |
| `DecimalRangeCheck` | sealed class | Finds a value that is not a decimal or falls outside an inclusive range. Name: `decimal-range`. |
| `RegexCheck` | sealed class | Finds a value that does not match a pattern, with a match timeout. Name: `regex`. |
| `DataQualityEngine` | sealed class | `Normalize`, `Check` and `FindDuplicates` over text records. |
| `QualityFinding` | sealed class | One check result: check, field, code, message and severity. |
| `QualitySeverity` | enum | `None`, `Info`, `Warning`, `Error`, `CheckTimeout`. |
| `DuplicateGroup` | sealed class | Records that share one composite key, with `Key` and `Records`. |
| `DuplicateReport` | sealed class | The groups that hold duplicates, plus summary counts. |

## Failure behavior

Every invalid input throws at once and names the parameter and the bad value:

| Exception | When |
|-----------|------|
| `ArgumentNullException` | A constructor or method gets a null argument it requires (a field name, a pattern, a normalizer, a record). |
| `ArgumentException` | `CaseNormalizer` gets a case mode that is not `Upper` or `Lower`; `DecimalRangeCheck` gets a minimum greater than its maximum. |

A `RegexCheck` match timeout is logged at Warning (through `AnointedAutomation.Logging.LogMessage`) and reported as a `QualityFinding` whose code is `check-timeout` and whose severity is `CheckTimeout`. The check does not throw or fall back to a match.

Input records are never mutated: `Normalize` returns a new record, and `FindDuplicates` examines the records it is given without changing them.

## Release notes

Version 1.0.0: initial release. Trim, case and whitespace-collapse normalizers; required, decimal range and regex field checks; the data quality engine with Normalize, Check and FindDuplicates.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
