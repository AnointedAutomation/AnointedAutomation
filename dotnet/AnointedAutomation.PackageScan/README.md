# AnointedAutomation.PackageScan

Jesus is King ✝️

Reads the full contents of installed npm and NuGet dependencies without executing any of them, inventories the network endpoints they name, and reports capability and threat findings with masked evidence, a verdict per package and an allow list that stops applying when the version or integrity hash changes.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.PackageScan.svg)](https://www.nuget.org/packages/AnointedAutomation.PackageScan) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.PackageScan.svg)](https://www.nuget.org/packages/AnointedAutomation.PackageScan)

## Installation

```bash
dotnet add package AnointedAutomation.PackageScan
```

- Target framework: `net10.0`
- Dependencies: AnointedAutomation.Logging

## Quick start

```csharp
using System.Threading;
using AnointedAutomation.PackageScan;

NodeModulesSource source = new NodeModulesSource("/path/to/project");
foreach (ScannedPackage package in source.ListPackages(CancellationToken.None))
{
    Console.WriteLine($"{package.Name} {package.Version} at {package.RootPath}");
}
```

`ArchiveSource` reads a single `.tgz` or `.nupkg` file under required `ArchiveLimits`, and `NuGetAssetsSource` reads an `obj/project.assets.json` restore graph and the package folders it names.

## API overview

- `IPackageSource` lists `ScannedPackage` items for one npm or NuGet tree.
- `NodeModulesSource`, `NuGetAssetsSource` and `ArchiveSource` are the three package sources.
- `ScannedPackage` carries the ecosystem, name, version, integrity hash, dependency kind and root path.
- `ArchiveReader` reads archives in memory, rejecting absolute paths, `..` segments and links while enforcing `ArchiveLimits`.
- `NetworkEndpoint`, `EndpointKind`, `ScanFinding`, `FindingKind`, `FindingPhase` and `ScanVerdict` model what a scan reports.

Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/master/dotnet/AnointedAutomation.PackageScan
