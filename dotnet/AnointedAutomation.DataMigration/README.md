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
| `MatchingConfiguration` | Configurable exact id fields, normalized blocking keys, weighted fuzzy fields, threshold, ambiguity margin, candidate bound and survivor policy. |
| `DataMigrationEngine` | `Run(records, configuration)` returns deterministic reviewable groups; input is never mutated and comparisons are bounded by blocking, never all-pairs. |
| `SurvivorPolicy` | `Unknown`, `KeepFirst`, `KeepLast`, `KeepHighestScore`, `Manual`. |
| `ReviewDecision` | `Unknown`, `Accept`, `Reject`, `Ambiguous`, `Defer`. |
| `MatchGroup` | One reviewable group: members, kind, survivor, best score, comparisons and contributions. |
| `EntityDecision` | Typed reviewer decision: record, group, decision, reason code, survivor and evidence field names only (no values). |
| `MatchingReport` | Version, rules, all groups, the review queue, counts and total comparisons. |

## Behavior

- **Exact ids.** Records whose configured exact id fields are all present and equal form exact groups. Missing identifiers are never treated as proof of duplication.
- **Blocking.** Non-exact records are blocked by normalized composite keys (`DataQualityEngine.FindDuplicates`), so only records sharing a block are compared.
- **Bounded fuzzy scoring.** Within each block, at most `MaxCandidatesPerBlock` candidates are scored with `Matching.MatchScorer`, so comparisons are bounded and never quadratic over the full input.
- **Ambiguity.** When at least two accepted candidates sit within the ambiguity margin, the group is `Ambiguous` and no survivor is chosen automatically.
- **Survivor policies.** `KeepFirst`, `KeepLast`, `KeepHighestScore` pick a survivor deterministically; `Manual` leaves the group in the review queue. Nothing is merged unless a deterministic policy expressly authorizes it.
- **Review queue.** `Ambiguous` and `Manual` groups are exposed through `MatchingReport.ReviewQueue`; a reviewer applies an `EntityDecision` (field names only, no personal values).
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
