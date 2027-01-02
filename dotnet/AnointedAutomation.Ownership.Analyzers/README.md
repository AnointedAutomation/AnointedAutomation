# AnointedAutomation.Ownership.Analyzers

Jesus is King ✝️

Opt-in Roslyn borrow checking for explicit ownership contracts: reports leases that stay live across `await` or `yield` (AA1009). The analyzer carries no reference to the Ownership assembly; ownership types are recognized by metadata name only.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Ownership.Analyzers.svg)](https://www.nuget.org/packages/AnointedAutomation.Ownership.Analyzers) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Ownership.Analyzers.svg)](https://www.nuget.org/packages/AnointedAutomation.Ownership.Analyzers)

## Installation

```bash
dotnet add package AnointedAutomation.Ownership.Analyzers
```

- Target framework: `netstandard2.0` (analyzer assembly, loaded into the compiler)
- Dependencies: none
- A development dependency: the assembly ships in `analyzers/dotnet/cs`, so the package has no `lib/` folder and adds no reference to your application.

## Rules

| ID | Rule | Default severity | Doc |
|----|------|------------------|-----|
| AA1009 | A lease must not stay live across `await` or `yield` | Warning | [AA1009](docs/AA1009.md) |

## Example

```csharp
ReadLease<Resource> read = TestAssets.Take<Resource>();
await Task.Yield(); // AA1009: the lease 'read' stays live across await
read.Dispose();
```

Dispose the lease before the suspension, or acquire it after the suspension. `Owner<T>` may cross an `await`; AA1009 scopes leases only.

## Configuration

```ini
[*.cs]
dotnet_diagnostic.AA1009.severity = warning
```
