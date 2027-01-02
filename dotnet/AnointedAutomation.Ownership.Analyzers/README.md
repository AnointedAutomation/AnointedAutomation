# AnointedAutomation.Ownership.Analyzers

Jesus is King ✝️

Roslyn analyzers for ownership contracts: a shared per-method ownership flow engine and rules AA1000 to AA1015. The analyzer recognizes the ownership types by metadata name only and carries no runtime dependency.

## Install

```bash
dotnet add package AnointedAutomation.Ownership.Analyzers
```

The package is a development dependency: the analyzer assembly ships in `analyzers/dotnet/cs`, so it adds no `lib/` folder and no runtime dependency. It coexists with `AnointedAutomation.Analyzers`.

## Strict build

By default the AA10xx rules are warnings. To make them errors in your project, opt in to strict mode:

```xml
<PropertyGroup>
  <AnointedOwnershipStrict>true</AnointedOwnershipStrict>
</PropertyGroup>
```

The package's `build/AnointedAutomation.Ownership.Analyzers.props` exposes the property to the analyzer as `build_property.AnointedOwnershipStrict` and appends AA1000 through AA1015 to `WarningsAsErrors` when it is `true`. Leaving it unset keeps standard mode; any value other than `true` or `false` reports AA1000 once and runs in standard mode.

## Required validation for build tools

Hosted runtime checks (such as `Owner<T>.Value` throwing `OwnershipViolationException`) are optional. They guard what the code can observe at runtime, and they do not replace required validation at a trust boundary. A build tool that must require ownership analysis calls `OwnershipValidation.Validate`:

```csharp
using System.Collections.Immutable;
using AnointedAutomation.Ownership.Analyzers;
using Microsoft.CodeAnalysis.CSharp;

ImmutableArray<OwnershipValidationError> errors = OwnershipValidation.Validate(compilation, cancellationToken);
```

`Validate` is synchronous and runs every ownership rule over the compilation as errors. It ignores IDE settings, `.editorconfig` severities and suppressions. Each error exposes `Id`, `Message`, `Location` and `WasSuppressed`. A diagnostic suppressed by a pragma or `SuppressMessage` is returned with `WasSuppressed` true. An analyzer failure becomes an AA1000 error with the message `ownership analysis failed: <type and message>` at the start of the first syntax tree. The analyzer assembly is referenced as a normal project reference, so the build tool adds no runtime package dependency to consumers of the analyzer NuGet.

This is required target validation. Hosted checks are optional and do not replace it, and this analyzer does not claim Rust-equivalent safety.

## Rules

AA1000, AA1001 and AA1007 report diagnostics today; the remaining ids are reserved for the rules listed below.

| Rule ID | Title | Severity |
|---------|-------|----------|
| [AA1000](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1000.md) | Invalid ownership configuration | Warning |
| [AA1001](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1001.md) | Use after move | Warning |
| AA1002 to AA1006 | Reserved | Reserved |
| [AA1007](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1007.md) | Unauthorized ownership escape | Warning |
| AA1008 to AA1015 | Reserved | Reserved |

## Configuration

| Key | Kind | Default | Meaning |
|-----|------|---------|---------|
| `AnointedOwnershipStrict` | bool | unset | Enables strict mode when set to `true` (ordinal, case-insensitive). Any other value reports AA1000. |
