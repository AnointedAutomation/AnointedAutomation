# AnointedAutomation.Ownership.Analyzers

Jesus is King ✝️

Roslyn analyzers for ownership contracts: the shared per-method ownership flow engine (live, moved, released and uncertain states through branches, loops and finally blocks) and rules AA1000 to AA1015.

## Install

```bash
dotnet add package AnointedAutomation.Ownership.Analyzers
```

The package is a development dependency: the analyzer assembly ships in `analyzers/dotnet/cs`, so it adds no `lib/` folder and no runtime dependency. It recognizes the ownership types by metadata name only and coexists with `AnointedAutomation.Analyzers`.

## Strict build

By default AA1001 to AA1015 are warnings and AA1000 reports an invalid configuration as an error. To make every AA10xx rule an error in your project, opt in to strict mode:

```xml
<PropertyGroup>
  <AnointedOwnershipStrict>true</AnointedOwnershipStrict>
</PropertyGroup>
```

The package's `build/AnointedAutomation.Ownership.Analyzers.props` exposes the property to the analyzer as `build_property.AnointedOwnershipStrict`, and the packed `build/AnointedAutomation.Ownership.Analyzers.targets` appends AA1000 through AA1015 to `WarningsAsErrors` when it is `true`. The targets file is imported after the project body, so setting the property in the consumer's csproj works. Leaving it unset keeps standard mode; any non-empty value other than `true` or `false` reports AA1000 once and runs in standard mode.

## Rules

AA1000, AA1001 and AA1014 report diagnostics today; the remaining ids are reserved for the rules listed below.

| Rule ID | Title | Severity |
|---------|-------|----------|
| [AA1000](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1000.md) | Invalid ownership configuration | Error |
| [AA1001](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1001.md) | Use after move | Warning |
| AA1002 | Use after release | Reserved |
| AA1003 | Double release | Reserved |
| AA1004 | Abandoned owner | Reserved |
| AA1005 | Implicit alias | Reserved |
| AA1006 | Uncertain state | Reserved |
| AA1007 | Exclusive write | Reserved |
| AA1008 | Unreleased owner exit | Reserved |
| AA1009 | Transition conflict | Reserved |
| AA1010 | Shared read | Reserved |
| AA1011 | Implicit copy | Reserved |
| AA1012 | Lease stale | Reserved |
| AA1013 | Generation mismatch | Reserved |
| [AA1014](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1014.md) | Release during lease | Warning |
| AA1015 | Moved struct | Reserved |

## Supported patterns

- `Owner<T>.Create`, `Owner<T>.Adopt` and calls marked `[ReturnsOwnership]` start a live owned resource.
- `x.Move()` moves `x` and returns the live successor.
- Passing `x` to a `[TransfersOwnership]` parameter moves `x`.
- `x.Dispose()` releases `x`.
- `owner.BorrowRead()` or `owner.BorrowWrite()` creates a lease; disposing or moving the owner while the lease is live reports AA1014.
- A use of `x` after it is moved on any path reports AA1001. The successor and a reassigned owner stay clean.

## Configuration

| Key | Kind | Default | Meaning |
|-----|------|---------|---------|
| `AnointedOwnershipStrict` | bool | unset | Enables strict mode when set to `true` (ordinal, case-insensitive). Any other value reports AA1000. |

## Hosted checks are optional

Hosted runtime checks (such as `Owner<T>.Value` throwing `OwnershipViolationException`) are optional. They guard what the compiler can observe; they are not a substitute for required validation at a trust boundary. This package analyzes source at build time and does not claim Rust-equivalent safety or built-in C# language support.
