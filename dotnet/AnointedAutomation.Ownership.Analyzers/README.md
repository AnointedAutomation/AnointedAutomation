# AnointedAutomation.Ownership.Analyzers

Jesus is King ✝️

Roslyn analyzers for AnointedAutomation ownership: AA1004 use after release, AA1005 double release and AA1008 abandoned owner at exit. The package installs as a development dependency: its assemblies go to `analyzers/dotnet/cs`, so it adds no reference and no `lib/` folder to your project.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Ownership.Analyzers.svg)](https://www.nuget.org/packages/AnointedAutomation.Ownership.Analyzers) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Ownership.Analyzers.svg)](https://www.nuget.org/packages/AnointedAutomation.Ownership.Analyzers)

## Installation

```bash
dotnet add package AnointedAutomation.Ownership.Analyzers
```

- Target framework: `netstandard2.0`
- Dependencies: none (the Roslyn compiler assemblies are private dependencies shipped inside the package)

## Supported patterns

Ownership is modeled on `Owner<T>` from `AnointedAutomation.Ownership`. An owner is created with `Owner<T>.Create`, `Owner<T>.Adopt`, `Owner<T>.Move` or a `[ReturnsOwnership]` method, and must be released exactly once with `Dispose()` or `using`.

| ID | Title | Default | Docs |
|----|-------|---------|------|
| AA1004 | Use after release | Warning | [AA1004](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1004.md) |
| AA1005 | Double release | Warning | [AA1005](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1005.md) |
| AA1008 | Abandoned owner at exit | Warning | [AA1008](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1008.md) |

## Unsupported cases

- Ordinary `IDisposable` objects that are not `Owner<T>`.
- Field-held owners and leases (`ReadLease<T>`, `WriteLease<T>`), tracked by separate analyzers.

## License

MIT. Copyright © Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE).