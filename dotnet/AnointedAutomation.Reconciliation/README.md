# AnointedAutomation.Reconciliation

Jesus is King ✝️

Compare two record sets by configured keys, ISO 4217 currency and a decimal amount tolerance: matched pairs, unmatched records on either side, conflicts and ambiguous sets, never assigning a record twice, with per-currency totals that balance. Pure, in-memory, no I/O and no dependencies.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Reconciliation.svg)](https://www.nuget.org/packages/AnointedAutomation.Reconciliation) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Reconciliation.svg)](https://www.nuget.org/packages/AnointedAutomation.Reconciliation)

## Installation

```bash
dotnet add package AnointedAutomation.Reconciliation
```

- Target framework: `net10.0`
- Dependencies: none

## Quick start

```csharp
using System;
using System.Collections.Generic;
using AnointedAutomation.Reconciliation;

Dictionary<string, string> invoice = new Dictionary<string, string>(StringComparer.Ordinal);
invoice.Add("invoice", "INV-1001");

ReconRecord left = new ReconRecord("L1", invoice, "USD", 120.50m);
ReconRecord right = new ReconRecord("R1", invoice, "USD", 120.51m);

ReconciliationOptions options = new ReconciliationOptions(new string[] { "invoice" }, 0.01m);
ReconciliationResult result = Reconciler.Reconcile(
    new ReconRecord[] { left },
    new ReconRecord[] { right },
    options);

Console.WriteLine(result.Matched.Count);         // 1
Console.WriteLine(result.Matched[0].LeftId);      // L1
Console.WriteLine(result.Matched[0].Difference);  // 0.01
Console.WriteLine(result.Totals[0].MatchedLeft);  // 120.50
```

The two records share the key `invoice` and the currency `USD`, and their amounts differ by 0.01, which the tolerance of 0.01 includes, so they match. The dictionary is copied into each record, so the caller can reuse or change it afterwards.

## API overview

Namespace: `AnointedAutomation.Reconciliation`.

| Type | Kind | Purpose |
|---|---|---|
| `ReconRecord` | sealed class | One record: `Id`, `Keys` (copied), `Currency` and `Amount`. |
| `ReconciliationOptions` | sealed class | The `KeyFields` records are bucketed by and the inclusive `Tolerance`. |
| `Reconciler` | static class | `Reconcile(left, right, options)` compares both sides and returns a `ReconciliationResult`. |
| `ReconciliationResult` | sealed class | `Matched`, `UnmatchedLeft`, `UnmatchedRight`, `Conflicts`, `Ambiguous` and `Totals`. |
| `MatchedPair` | sealed class | One pair: `LeftId`, `RightId` and `Difference` (right amount less left amount). |
| `ReconConflict` | sealed class | One bucket's leftovers: `LeftIds`, `RightIds` and `SmallestAbsoluteDifference`. |
| `AmbiguousSet` | sealed class | One connected group with more than one possible pair: `LeftIds` and `RightIds`, nothing assigned. |
| `CurrencyTotals` | sealed class | `Currency` with `LeftTotal`, `RightTotal`, `MatchedLeft`, `MatchedRight`, `RemainingLeft` and `RemainingRight`. |

What `Reconcile` does:

- Records are bucketed by the configured key field values and the currency; only records of one bucket can pair.
- Inside a bucket the tolerance is inclusive: `|right - left| <= tolerance` is an edge. Edges merge into connected components. One left with one right is `Matched`; any larger component is `Ambiguous` and assigns nothing, so no record is ever counted twice.
- Records that reached nothing become one `ReconConflict` per bucket when both sides have such records, with the smallest absolute difference across them; otherwise their ids are `UnmatchedLeft` or `UnmatchedRight`.
- Every record of both sides appears in exactly one of those outcomes.
- Every list is sorted ordinally by id (totals by currency), so reordering the input gives the same result.
- Per currency, `LeftTotal == MatchedLeft + RemainingLeft` and `RightTotal == MatchedRight + RemainingRight`, where everything not in a matched pair is remaining.
- Complexity is O(n log n + E) in the number of records and edges: bucketing is a dictionary, the edges come from a binary search per left record, and the components from a union-find.

## Failure behavior

Caller programming errors fail fast at the public boundary; problems in caller data come back as findings, never as an exception.

| Exception | When |
|---|---|
| `ArgumentNullException` | `Reconcile` gets a null `left`, `right` or `options`, or a list holds a null record; `ReconRecord` gets a null `id`, `keys` or `currency`; `ReconciliationOptions` gets a null `keyFields`. |
| `ArgumentException` | A side repeats an id; a record carries no value for a key field; a record `id` is empty; a `currency` is not three upper-case ASCII letters; a key field name is null, empty or listed twice; `keyFields` is empty; the `tolerance` is negative. |

A value the caller did not give is never invented: there are no defaults, no fallbacks and no clock reads.

## Release notes

### 1.0.0

- `Reconciler.Reconcile(left, right, options)` matches records by configured key fields, currency and an inclusive decimal amount tolerance, and returns matched pairs, unmatched ids per side, one conflict per bucket of leftovers and ambiguous sets that assign nothing.
- `ReconRecord` copies its key dictionary, refuses a currency that is not three upper-case ASCII letters, and keeps `Id`, `Keys`, `Currency` and `Amount` read-only.
- `ReconciliationOptions` validates the key field list (at least one, each non-empty and listed once) and a non-negative tolerance.
- `CurrencyTotals` reports `LeftTotal`, `RightTotal`, `MatchedLeft`, `MatchedRight`, `RemainingLeft` and `RemainingRight` per currency, and the two identities hold by construction.
- Every output is sorted ordinally, so reordering the input preserves the pairings.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.
