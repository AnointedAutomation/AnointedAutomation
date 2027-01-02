# AnointedAutomation.Ownership.Analyzers

Jesus is King ✝️

Roslyn analyzers for ownership contracts: the shared per-method ownership flow engine (live, moved, released and uncertain states through branches, loops and finally blocks) and rules AA1000 to AA1015.

## Rules

| Rule ID | Title | Severity |
|---------|-------|----------|
| AA1000 | Invalid ownership configuration | Error |
| AA1001 | Use after move | Warning |
| AA1013 | Conflicting capture in concurrent operation | Warning |

## Supported patterns

- `Owner<T>.Create`, `Owner<T>.Adopt` and calls marked `[ReturnsOwnership]` start a live owned resource.
- `x.Move()` moves `x` and returns the live successor.
- Passing `x` to a `[TransfersOwnership]` parameter moves `x`.
- `x.Dispose()` releases `x`.
- A use of `x` after it is moved on any path reports AA1001. The successor and a reassigned owner stay clean.

## Configuration

| Key | Kind | Default | Meaning |
|-----|------|---------|---------|
| `AnointedOwnershipStrict` | bool | unset | Enables strict mode when set to `true` (ordinal, case-insensitive). Any other value reports AA1000. |

## Installation

```bash
dotnet add package AnointedAutomation.Ownership.Analyzers
```
