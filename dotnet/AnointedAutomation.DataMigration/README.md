# AnointedAutomation.DataMigration

Jesus is King ✝️

Exact and fuzzy entity matching for data migration: resolve duplicate candidates across disparate sources without silent loss or merging unrelated people or products.

## Installation

```bash
dotnet add package AnointedAutomation.DataMigration
```

- Target framework: `net10.0`
- Dependencies: `AnointedAutomation.DataQuality`, `AnointedAutomation.Matching`

## What is inside

| Type | Purpose |
|---|---|
| `MigrationRecord` | One source row: a stable id, a field dictionary and optional lineage that is never merged. |
| `MatchingConfiguration` | Configurable exact id fields, normalized blocking keys, weighted fuzzy fields, threshold, ambiguity margin, candidate and comparison bounds and survivor policy. |
| `DataMigrationEngine` | `Run(records, configuration)` returns deterministic reviewable groups; `FindProbableDuplicatePairs(records, configuration, cancellationToken, out truncatedBlockCount)` returns accepted pairs within the same blocking and per-block caps; `ApplyDecisions(report, decisions)` applies reviewer decisions to a new report. Input is never mutated and comparisons are bounded by blocking, never all-pairs. |
| `SurvivorPolicy` | `Unknown`, `KeepFirst`, `KeepLast`, `KeepHighestScore`, `Manual`. |
| `ReviewDecision` | `Unknown`, `Accept`, `Reject`, `Ambiguous`, `Defer`. |
| `MatchGroup` | One reviewable group: members, kind, survivor, best score, comparisons, contributions and applied decisions. |
| `EntityDecision` | Typed reviewer decision: record, group, decision, reason code, survivor and evidence field names only (no values). |
| `ProbableDuplicatePair` | One accepted probable-duplicate pair scored inside a normalized blocking block. |

## Behavior

- **Exact ids.** Records whose configured exact id fields are all present and equal after trim, NFC composition and case folding (when `IgnoreCase` is on) form exact groups. Missing identifiers are never treated as proof of duplication.
- **Blocking.** Non-exact records are blocked by normalized composite keys (`DataQualityEngine.FindDuplicates`), so only records sharing a block are compared.
- **Bounded fuzzy scoring.** Each block is compared with `Matching.MatchScorer` up to `MaxCandidatesPerBlock` members and `MaxComparisonsPerBlock` comparisons. A block over either bound becomes an `Incomplete` group with every member retained for review and `TruncatedBlockCount` reported, so no record is silently dropped.
- **Accepted pairs.** Fuzzy groups are built from accepted pair edges; a non-matching member of a shared block stays unmatched instead of being merged into someone else's group.
- **Ambiguity.** When a member has at least two accepted candidates within the ambiguity margin, the group is `Ambiguous` and no survivor is chosen automatically.
- **Survivor policies.** `KeepFirst`, `KeepLast`, `KeepHighestScore` pick a survivor deterministically; `KeepHighestScore` chooses the earlier stable source index of the best-scoring pair. `Manual` leaves the group in the review queue. Nothing is merged unless a deterministic policy expressly authorizes it.
- **Review queue.** `Ambiguous`, `Manual` and `Incomplete` groups, plus deferred decisions, are exposed through `MatchingReport.ReviewQueue`. `ApplyDecisions(report, decisions)` validates and applies typed `EntityDecision` values (`Accept`, `Reject`, `Ambiguous`, `Defer`) into a new report without mutating the original; rejected groups retain their best score and contributions as false-positive evidence, and evidence carries field names only, no personal values.
- **Determinism.** Stable source order, ordinal comparisons and fixed rules make the result repeatable; source records are unchanged.

## Safety

- No automatic merge unless the survivor policy expressly authorizes it.
- Equal names or missing identifiers are never treated as proof.
- Source row lineage is preserved and false-positive evidence is retained.
- No external AI; rules and engine version are reported.
- No personal values are recorded in evidence or logs.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.
