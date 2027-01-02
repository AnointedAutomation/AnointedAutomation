# AnointedAutomation.Ownership.Analyzers

Jesus is King ✝️

Roslyn analyzers for ownership contracts: the shared per-method ownership flow engine (live, moved, released and uncertain states through branches, loops and finally blocks) and the implemented rules AA1000, AA1001, AA1004, AA1005 and AA1008. The other AA1002, AA1003, AA1006, AA1007, AA1009 to AA1015 ids are reserved for follow-up issues.

## Rules

| Rule ID | Title | Severity | Docs |
|---------|-------|----------|------|
| AA1000 | Invalid ownership configuration | Error | [AA1000](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1000.md) |
| AA1001 | Use after move | Warning | [AA1001](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1001.md) |
| AA1004 | Use after release | Warning | [AA1004](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1004.md) |
| AA1005 | Double release | Warning | [AA1005](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1005.md) |
| AA1008 | Abandoned owner at exit | Warning | [AA1008](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1008.md) |

## Supported patterns

- `Owner<T>.Create`, `Owner<T>.Adopt` and calls marked `[ReturnsOwnership]` start a live owned resource.
- `x.Move()` moves `x` and returns the live successor.
- Passing `x` to a `[TransfersOwnership]` parameter moves `x`.
- `x.Dispose()` releases `x`, and a `using` declaration or statement releases it at the end of its scope.
- A use of `x` after it is moved on any path reports AA1001. A `Dispose()` on a released resource reports AA1005. Any other use of a released resource reports AA1004. AA1001 wins for a moved resource, AA1005 wins for a release with a prior release, and AA1004 covers the remaining released uses. The successor and a reassigned owner stay clean.
- AA1008 reports an owned resource that is still live at any method exit, at the operation that created it or at the parameter declaration.

## Configuration

| Key | Kind | Default | Meaning |
|-----|------|---------|---------|
| `AnointedOwnershipStrict` | bool | unset | Enables strict mode when set to `true` (ordinal, case-insensitive). Any other value reports AA1000. |

## Installation

```bash
dotnet add package AnointedAutomation.Ownership.Analyzers
```

- Target framework: `netstandard2.0`
- Dependencies: none (the Roslyn compiler assemblies are private dependencies shipped inside the package)
- The package is an analyzer-only development dependency: its assembly goes to `analyzers/dotnet/cs`, so it adds no reference and no `lib/` folder to your project. The analyzer resolves `Owner<T>` and the ownership attributes by metadata name and has no runtime dependency on the Ownership assembly.