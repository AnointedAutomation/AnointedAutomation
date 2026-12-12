# AnointedAutomation.Algorithms

Jesus is King ✝️

Reusable algorithms with no dependencies for the AnointedAutomation suite. Today it ships a pure C# QR code encoder (ISO/IEC 18004) with Reed-Solomon error correction, for developers who need QR codes without pulling in a native or third party imaging library.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Algorithms.svg)](https://www.nuget.org/packages/AnointedAutomation.Algorithms) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Algorithms.svg)](https://www.nuget.org/packages/AnointedAutomation.Algorithms)

## Installation

```bash
dotnet add package AnointedAutomation.Algorithms
```

- Target framework: `net10.0`
- Dependencies: none

## Quick start

```csharp
using System;
using AnointedAutomation.Algorithms.QrCode;

QrMatrix matrix = QrEncoder.Encode("https://store.anointed.company", QrErrorCorrectionLevel.M);

for (int y = 0; y < matrix.Size; y++)
{
    for (int x = 0; x < matrix.Size; x++)
    {
        Console.Write(matrix.IsDark(x, y) ? "##" : "  ");
    }
    Console.WriteLine();
}
```

To turn the matrix into an SVG or PNG, add [AnointedAutomation.Imaging](https://www.nuget.org/packages/AnointedAutomation.Imaging).

## Algorithm catalog

Anything that wraps around is a circle: clocks, compass headings, weekdays, months, ring buffers and rotating schedules. Learn it once, then recognize it everywhere.

Every algorithm stays a plain `public static` method, so any .NET code calls it directly. The catalog is an optional discovery layer on top, never required:

```bash
dotnet add package AnointedAutomation.Algorithms
```

```csharp
using AnointedAutomation.Algorithms.Circular;

long hour = CircularArithmetic.WrapAdd(11, 3, 12);      // 3 hours after 11 on a 12 hour clock: 2
long back = CircularArithmetic.WrapAdd(1, -3, 12);      // 3 hours before 1: 10
long gap = CircularArithmetic.WrapDistance(11, 1, 12);  // shortest way round: 2
```

Every algorithm in the library carries an `[Algorithm]` attribute that says, in plain words, the pattern it solves, its inputs, its output and one worked example. `AlgorithmCatalog.All` reads those attributes from the public static methods, so a person or a tool finds an algorithm by what it is for:

```csharp
using System.Collections.Generic;
using AnointedAutomation.Algorithms;

IReadOnlyList<AlgorithmInfo> all = AlgorithmCatalog.All;
AlgorithmInfo? info;
if (AlgorithmCatalog.TryFind("wrap-add", out info))
{
    Console.WriteLine(info.Example); // wrap-add 11 3 12 => 2
}
```

The [anointed-algo](https://www.nuget.org/packages/AnointedAutomation.Algorithms.Cli) dotnet tool is the same catalog on a command line.

## Run it from one file

.NET 10 runs a single C# file, so you can try an algorithm without a project. Create `calc.cs`:

```csharp
#:package AnointedAutomation.Algorithms@*
using AnointedAutomation.Algorithms;
using AnointedAutomation.Algorithms.Circular;

Console.WriteLine(CircularArithmetic.WrapAdd(11, 3, 12)); // 2

foreach (AlgorithmInfo a in AlgorithmCatalog.All)
{
    Console.WriteLine($"{a.Name}\t{a.Pattern}");
}
```

Run `dotnet run calc.cs`. The first run builds; cached runs take about 0.3 s.

## API overview

Namespaces: `AnointedAutomation.Algorithms.QrCode`, `AnointedAutomation.Algorithms.Circular` and `AnointedAutomation.Algorithms`.

| Type | Kind | Purpose |
|---|---|---|
| `QrEncoder` | static class | `QrMatrix Encode(string text, QrErrorCorrectionLevel ecc = QrErrorCorrectionLevel.M)` encodes UTF-8 text into a QR symbol. |
| `QrMatrix` | sealed class | The encoded symbol. `int Size` is the module count per side; `bool IsDark(int x, int y)` reads one module. |
| `QrErrorCorrectionLevel` | enum | `L` (~7% recovery), `M` (~15%), `Q` (~25%), `H` (~30%). |
| `CircularArithmetic` | static class | `long WrapAdd(long value, long step, long size)` and `long WrapDistance(long from, long to, long size)` do modular arithmetic on any circle. |
| `AlgorithmCatalog` | static class | `All` lists every algorithm, and `TryFind(name, out info)` finds one by its kebab-case name. |
| `AlgorithmInfo` | sealed class | One catalog entry: name, pattern, inputs, output, example, `Method` and `Parameters`. |
| `AlgorithmAttribute` | attribute | Describes one public static method: name, pattern, inputs, output and example. |

What `Encode` does for you:

- Byte mode (the input is encoded as UTF-8).
- Automatic version selection: the smallest version from 1 to 10 that fits the data.
- Reed-Solomon error correction with block interleaving.
- Finder, timing and alignment patterns, plus format and version information (BCH coded).
- Automatic mask selection using the four ISO/IEC 18004 penalty rules.

Galois field arithmetic, the Reed-Solomon encoder, mask scoring and the version tables are internal implementation details, not public API.

## Capacity and errors

Versions 1 to 10 are supported (up to 57 x 57 modules). The maximum payload, in UTF-8 bytes, is:

| Level | Max bytes |
|---|---|
| `L` | 271 |
| `M` | 213 |
| `Q` | 151 |
| `H` | 119 |

`Encode` throws `ArgumentNullException` when `text` is null and `ArgumentException` when the text does not fit any supported version. That comfortably covers URLs and short text.

## Related packages

- [AnointedAutomation.Imaging](https://www.nuget.org/packages/AnointedAutomation.Imaging): renders a `QrMatrix` to SVG or PNG.

## Release notes

### 1.1.2: circle arithmetic and the catalog

- `CircularArithmetic.WrapAdd(value, step, size)` and `CircularArithmetic.WrapDistance(from, to, size)` do modular arithmetic on any circle and refuse a size of zero or less.
- `AlgorithmAttribute`, `AlgorithmInfo` and `AlgorithmCatalog` describe every algorithm in plain words and find one by its kebab-case name.
- The package description and tags now name the catalog and the circle arithmetic.

### 1.1.0: nullable reference types

The package is now compiled with nullable reference types enabled, so consumers with nullable enabled see accurate annotations. No public signature changed:

- `QrEncoder.Encode(string text, QrErrorCorrectionLevel ecc)`: `text` is non-nullable. A null `text` still throws `ArgumentNullException`, now through `ArgumentNullException.ThrowIfNull`.
- `QrMatrix` members are unchanged and never return null.
- Internal lookup tables no longer hold null placeholders for the unused version 0.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
