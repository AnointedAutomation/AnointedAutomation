# AnointedAutomation.Scheduling

Jesus is King ✝️

Recurrence schedule calculations: daily, weekly and monthly occurrences in a caller-supplied IANA time zone, with documented rules for DST gaps, DST overlaps and month-end days.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Scheduling.svg)](https://www.nuget.org/packages/AnointedAutomation.Scheduling) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Scheduling.svg)](https://www.nuget.org/packages/AnointedAutomation.Scheduling)

## Installation

```bash
dotnet add package AnointedAutomation.Scheduling
```

- Target framework: `net10.0`
- Dependencies: none

Namespace: `AnointedAutomation.Scheduling`.

## What is inside

| Type | Purpose |
|---|---|
| `RecurrenceFrequency` | Enum: `Unknown` (reserved, rejected by the rule), `Daily`, `Weekly`, `Monthly`. |
| `RecurrenceRule` | A sealed rule: anchor local date-time (Kind = Unspecified), `TimeZoneInfo`, frequency, positive interval. |
| `RecurrenceCalculator` | Static calculator with `Next`, `Take`, `Between`; `MaxOccurrences = 10000`. |
| `LocalTimeResolver` | Internal helper that converts a local `DateTime` to a UTC `DateTimeOffset` applying the DST gap and overlap policies. |

## Quick start

```csharp
using AnointedAutomation.Scheduling;
using System;
using System.Collections.Generic;
using System.Linq;

TimeZoneInfo ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
RecurrenceRule rule = new RecurrenceRule(
    anchorLocal: new DateTime(2027, 1, 31, 10, 0, 0, DateTimeKind.Unspecified),
    timeZone: ny,
    frequency: RecurrenceFrequency.Monthly,
    interval: 1);

DateTimeOffset after = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
List<DateTimeOffset> occurrences = RecurrenceCalculator.Take(rule, after, 3).ToList();
// Returns the next 3 monthly occurrences clamped to month-end (Jan 31, Feb 28, Mar 31) as UTC DateTimeOffset.
```

## API overview

| Member | Returns | Description |
|---|---|---|
| `RecurrenceFrequency` | enum | `Unknown = 0` (not valid in a rule), `Daily = 1`, `Weekly = 2`, `Monthly = 3`. |
| `RecurrenceRule.AnchorLocal` | `DateTime` | The first local occurrence (Kind = Unspecified). |
| `RecurrenceRule.TimeZone` | `TimeZoneInfo` | The IANA time zone for all occurrences. |
| `RecurrenceRule.Frequency` | `RecurrenceFrequency` | Daily, Weekly or Monthly. |
| `RecurrenceRule.Interval` | `int` | Positive number of frequency units between occurrences. |
| `RecurrenceCalculator.MaxOccurrences` | `const int` | Hard limit per call (10000). |
| `RecurrenceCalculator.Next(rule, afterExclusive)` | `DateTimeOffset` | First occurrence strictly after `afterExclusive`. |
| `RecurrenceCalculator.Take(rule, afterExclusive, count)` | `IReadOnlyList<DateTimeOffset>` | First `count` occurrences (1..MaxOccurrences) strictly after `afterExclusive`. |
| `RecurrenceCalculator.Between(rule, afterExclusive, untilInclusive)` | `IReadOnlyList<DateTimeOffset>` | All occurrences strictly after `afterExclusive` and on or before `untilInclusive` (throws if more than MaxOccurrences). |

## Failure behavior

- `RecurrenceRule` constructor throws `ArgumentNullException` if `timeZone` is null, `ArgumentException` if `anchorLocal.Kind` is not `Unspecified`, `ArgumentOutOfRangeException` if `frequency` is not `Daily`, `Weekly` or `Monthly` (including `Unknown`), or if `interval <= 0`.
- `RecurrenceCalculator.Take` throws `ArgumentOutOfRangeException` if `count` is not in 1..MaxOccurrences.
- `RecurrenceCalculator.Between` throws `ArgumentException` if `untilInclusive < afterExclusive`, or if the number of occurrences would exceed `MaxOccurrences`.
- All returned `DateTimeOffset` values have `Offset == TimeSpan.Zero` (UTC).
- Start is exclusive, end is inclusive.
- Caller programming errors throw; problems in caller data are returned as findings, never thrown (this library has no data inputs beyond the rule and instants).

## DST and month-end policies (documented, one policy each)

- **DST gap (spring forward):** when the local time does not exist (e.g., 02:30 on the spring-forward day in America/New_York), the instant is moved forward by the gap length (02:30 -> 03:30 EDT).
- **DST overlap (fall back):** when the local time occurs twice (e.g., 01:30 on the fall-back day), the EARLIER instant is used (first offset).
- **Monthly on a missing day:** when the anchor day does not exist in the target month (e.g., 31st in February), the day is clamped to the last day of that month (Feb 28 or 29). The clamped day is used for that occurrence only; subsequent occurrences return to the anchor day (e.g., Jan 31 -> Feb 28 -> Mar 31).

Occurrence k (k >= 0) is ALWAYS computed from the anchor (anchor + k * interval days/weeks/months), never by adding to the previous occurrence, so month-end dates never drift.

## Release notes

### 1.0.0

Initial release. Daily, weekly and monthly recurrences with IANA time zone support, documented DST and month-end policies, and a hard bound of 10000 occurrences per call.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)