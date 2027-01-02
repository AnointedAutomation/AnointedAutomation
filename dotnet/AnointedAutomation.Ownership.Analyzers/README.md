# AnointedAutomation.Ownership.Analyzers

Jesus is King ✝️

Roslyn analyzers for ownership contracts: the shared per-method ownership flow engine (live, moved, released and uncertain states through branches, loops and finally blocks) and rules AA1000 to AA1014.

## Rules

| Rule ID | Title | Severity |
|---------|-------|----------|
| AA1000 | Invalid ownership configuration | Error |
| AA1001 | Use after move | Warning |
| AA1002 | Two write leases | Warning |
| AA1003 | Double release | Warning |
| AA1010 | Write through read lease | Warning |
| AA1014 | Release during lease | Warning |

## Supported patterns

- `Owner<T>.Create`, `Owner<T>.Adopt` and calls marked `[ReturnsOwnership]` start a live owned resource.
- `x.Move()` moves `x` and returns the live successor.
- Passing `x` to a `[TransfersOwnership]` parameter moves `x`.
- `x.Dispose()` releases `x`.
- A use of `x` after it is moved on any path reports AA1001. The successor and a reassigned owner stay clean.
- Two write leases on the same resource reports AA1002.
- Read and write overlap on the same resource reports AA1003.
- Writing through a read lease that is still live reports AA1010.
- The owner being released or moved while a lease is live reports AA1014.

## Configuration

| Key | Kind | Default | Meaning |
|-----|------|---------|---------|
| `AnointedOwnershipStrict` | bool | unset | Enables strict mode when set to `true` (ordinal, case-insensitive). Any other value reports AA1000. |

## Installation

```bash
dotnet add package AnointedAutomation.Ownership.Analyzers
```
