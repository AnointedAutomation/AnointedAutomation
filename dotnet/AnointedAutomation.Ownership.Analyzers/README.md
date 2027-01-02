# AnointedAutomation.Ownership.Analyzers

Jesus is King ✝️

Roslyn analyzers for ownership contracts: the shared per-method ownership flow engine (live, moved, released and uncertain states through branches, loops and finally blocks) and rules AA1000 to AA1007. This package includes AA1001 use after move, AA1006 borrow escape and AA1007 ownership escape.

## Rules

| Rule ID | Title | Severity | Doc |
|---------|-------|----------|-----|
| AA1000 | Invalid ownership configuration | Error | [AA1000](docs/AA1000.md) |
| AA1001 | Use after move | Warning | [AA1001](docs/AA1001.md) |
| AA1006 | Borrow outlives its scope | Warning | [AA1006](docs/AA1006.md) |
| AA1007 | Unauthorized ownership escape | Warning | [AA1007](docs/AA1007.md) |

## Supported patterns

- `Owner<T>.Create`, `Owner<T>.Adopt` and calls marked `[ReturnsOwnership]` start a live owned resource.
- `x.Move()` moves `x` and returns the live successor.
- Passing `x` to a `[TransfersOwnership]` parameter moves `x`.
- `x.Dispose()` releases `x`.
- A use of `x` after it is moved on any path reports AA1001. The successor and a reassigned owner stay clean.
- A lease-derived value that is returned, stored, captured or passed to an unscoped metadata parameter reports AA1006; copying an unmanaged value or `string` is clean.
- An owner that is returned, stored, captured or passed without an explicit transfer reports AA1007; `[ReturnsOwnership]`, `[OwnedField]` and `[TransfersOwnership]` accept the escape.

## Configuration

| Key | Kind | Default | Meaning |
|-----|------|---------|---------|
| `AnointedOwnershipStrict` | bool | unset | Enables strict mode when set to `true` (ordinal, case-insensitive). Any other value reports AA1000. |

## Required validation for build tools

`AnointedAutomation.Ownership.Analyzers` also exposes `OwnershipValidation.Validate`, a synchronous API that runs every ownership rule over a compilation as required errors, ignoring IDE settings, editorconfig severities and suppressions. Use it in build tools and source generators that must fail a target build when an ownership rule is violated, even when the rule is suppressed or disabled in the project. A skipped analysis or a suppressed violation fails the strict target build.

```csharp
ImmutableArray<OwnershipValidationError> errors =
    OwnershipValidation.Validate(compilation, cancellationToken);
```

Unlike the optional hosted analyzer checks, required validation never fails open: generated code is analyzed and reported, and a warning level of zero is raised to at least one.

## Installation

```bash
dotnet add package AnointedAutomation.Ownership.Analyzers
```