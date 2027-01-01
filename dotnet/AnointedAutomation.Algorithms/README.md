# AnointedAutomation.Algorithms

Jesus is King ✝️

Reusable algorithms with no dependencies for the AnointedAutomation suite. Today it ships a pure C# QR code encoder (ISO/IEC 18004) with Reed-Solomon error correction, for developers who need QR codes without pulling in a native or third party imaging library. It also carries a self-describing catalog of algorithms: circle arithmetic, scalar math ported from the Stride game engine, and image difference hashing.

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

The scalar algorithms come from the Stride game engine, in five pattern-named areas:

- Interpolation: `lerp`, `inverse-lerp`, `smooth-step`, `smoother-step`, `exp-decay`.
- Ranges: `clamp`, `snap`, `is-in-range`.
- Binary rounding: `next-power-of-two`, `previous-power-of-two`, `align-up`, `align-down`, `is-aligned`.
- Angles: `degrees-to-radians` and the degree, radian, gradian and revolution conversions.
- Color: `srgb-to-linear`, `linear-to-srgb`.
- Hashing: `stable-bucket` puts a salt and key in the same bucket every run for percentage rollouts, A/B splits and sharding; `difference-hash-64` computes a 64-bit fingerprint of an 8 by 9 grayscale image so near-identical images differ in few bits.

```csharp
using AnointedAutomation.Algorithms.Interpolation;
using AnointedAutomation.Algorithms.Ranges;

double half = InterpolationMath.Lerp(0, 10, 0.25); // a quarter of the way: 2.5
double price = RangeMath.Snap(1.23, 0.05);         // rounded to five cents: 1.25
```

### Find, then refute

`FindThenRefute.RunAsync` checks candidate findings with an independent `IRefuter`. Each `Finding` states its core claim apart from its auxiliary assumptions, its evidence and warrant, a prediction that locks when testing starts, and the observation that would refute it (required). Statistical findings carry a `StatisticalTest`; several in one run are screened with Benjamini and Hochberg at their shared alpha. Act only on `Survivors`: `Weakened` (only an auxiliary broke) and `Untestable` are reported, never acted on.

```csharp
using AnointedAutomation.Algorithms.Verification;

FindThenRefuteResult<Finding> result = await FindThenRefute.RunAsync(
    findings, refuter, maxConcurrency: 4, maxAuxiliaryRescues: 1,
    onRefuterError: (finding, error) => log.Warning(finding.Claim, error), cancellationToken);
```

It is listed in `AlgorithmCatalog` with `inProcessOnly` set, so the command-line tool does not offer it.

### Business days

`BusinessDays.Between(start, end, holidays)` counts the working days in (start, end], negated when end is below start, and `BusinessDays.Add(start, businessDays, holidays)` steps forward to the n-th working day after start; holidays remove working days and a null holidays set throws.

```csharp
using System.Collections.Generic;
using AnointedAutomation.Algorithms.Calendar;

IReadOnlySet<DateOnly> noHolidays = new HashSet<DateOnly>();
int count = BusinessDays.Between(new DateOnly(2026, 12, 17), new DateOnly(2026, 12, 21), noHolidays); // 2
```

It is listed in `AlgorithmCatalog` with `inProcessOnly` set, so the command-line tool does not offer it.

### Ranking

`RankingQuality.Ndcg(relevancesInRankedOrder, k, exponentialGain)` grades a ranked list against relevance judgments: each gain (the relevance, or 2^relevance - 1 when `exponentialGain` is set) is divided by log2(rank + 1), and the sum over the first k ranks is divided by the same sum for the judgments sorted descending. A k below one or a negative or NaN relevance throws, and an all-zero list throws because the ideal gain is zero.

```csharp
using AnointedAutomation.Algorithms.Ranking;

double score = RankingQuality.Ndcg(new double[] { 3, 2, 1 }, 3, false); // 1
```

It is listed in `AlgorithmCatalog` with `inProcessOnly` set, so the command-line tool does not offer it.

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

Namespaces: `AnointedAutomation.Algorithms.QrCode`, `AnointedAutomation.Algorithms.Circular`, `AnointedAutomation.Algorithms.Interpolation`, `AnointedAutomation.Algorithms.Ranges`, `AnointedAutomation.Algorithms.Binary`, `AnointedAutomation.Algorithms.Angles`, `AnointedAutomation.Algorithms.Color`, `AnointedAutomation.Algorithms.Graphs`, `AnointedAutomation.Algorithms.Calendar`, `AnointedAutomation.Algorithms.Ranking` and `AnointedAutomation.Algorithms`.

| Type | Kind | Purpose |
|---|---|---|
| `QrEncoder` | static class | `QrMatrix Encode(string text, QrErrorCorrectionLevel ecc = QrErrorCorrectionLevel.M)` encodes UTF-8 text into a QR symbol. |
| `QrMatrix` | sealed class | The encoded symbol. `int Size` is the module count per side; `bool IsDark(int x, int y)` reads one module. |
| `QrErrorCorrectionLevel` | enum | `L` (~7% recovery), `M` (~15%), `Q` (~25%), `H` (~30%). |
| `CircularArithmetic` | static class | `long WrapAdd(long value, long step, long size)` and `long WrapDistance(long from, long to, long size)` do modular arithmetic on any circle. |
| `InterpolationMath` | static class | `Lerp`, `InverseLerp`, `SmoothStep`, `SmootherStep` and `ExpDecay` blend, ease and decay single numbers. |
| `RangeMath` | static class | `Clamp(value, min, max)`, `Snap(value, step)` and `IsInRange(value, min, max)` keep a number inside limits or on a grid. |
| `BinaryMath` | static class | `NextPowerOfTwo`, `PreviousPowerOfTwo`, `AlignUp`, `AlignDown` and `IsAligned` round whole numbers to powers of two and to alignments. |
| `AngleConversion` | static class | The eleven conversions between degrees, radians, gradians and revolutions. |
| `SrgbColor` | static class | `SRgbToLinear(value)` and `LinearToSRgb(value)` convert one color channel between the screen and linear light. |
| `TopologicalSort` | static class | `TryStableOrder(nodeCount, edgeFrom, edgeTo, out order, out cycle)` orders nodes with prerequisites first and returns a cycle when ordering fails. |
| `BusinessDays` | static class | `Between(start, end, holidays)` counts the working days in (start, end], negated when end is below start, and `Add(start, businessDays, holidays)` steps forward to the n-th working day after start; holidays remove working days. |
| `RankingQuality` | static class | `Ndcg(relevancesInRankedOrder, k, exponentialGain)` grades a ranked list against relevance judgments with normalised discounted cumulative gain at k. |
| `DifferenceHash` | static class | `DifferenceHash64(grayscale9x8)` fingerprints an 8 by 9 grayscale image as 64 bits from left-to-right pixel comparisons. |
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

### 1.1.9: ranking quality

- `AnointedAutomation.Algorithms.Ranking.RankingQuality.Ndcg(relevancesInRankedOrder, k, exponentialGain)` grades a ranked list against relevance judgments with normalised discounted cumulative gain at k, using gain 2^relevance - 1 when `exponentialGain` is set. A k below one, a negative or NaN relevance, or an all-zero list (undefined ratio) throws.

### 1.1.8: business days

- `AnointedAutomation.Algorithms.Calendar.BusinessDays.Between(start, end, holidays)` counts the working days in (start, end], negated when end is below start, and `AnointedAutomation.Algorithms.Calendar.BusinessDays.Add(start, businessDays, holidays)` steps forward to the n-th working day after start; holidays remove working days and a null holidays set throws.
- `AnointedAutomation.Algorithms.Hashing.DifferenceHash.DifferenceHash64(grayscale9x8)` takes 8 rows of 9 grayscale bytes in row-major order and returns a 64-bit fingerprint. Bit `r*8+c` is set when `pixel[r,c]` is greater than `pixel[r,c+1]`, so near-identical images differ in few bits.
- A null image throws `ArgumentNullException`, and a length other than 72 throws `ArgumentException`. The algorithm is listed in the catalog as `difference-hash-64` with `inProcessOnly` set, because its byte-array input and `ulong` result do not cross a command line.

### 1.1.5: stable bucket

- `AnointedAutomation.Algorithms.Hashing.StableBucket.Bucket(salt, key, buckets)` hashes the UTF-8 bytes of `salt + "\n" + key` with SHA-256, reads the first 8 bytes big-endian as a `ulong` and returns that value modulo `buckets`, so the same key always lands in the same bucket across runs and platforms.

### 1.1.4: topological sort

- `AnointedAutomation.Algorithms.Graphs.TopologicalSort.TryStableOrder(nodeCount, edgeFrom, edgeTo, out order, out cycle)` orders nodes with a stable Kahn sort (lowest ready index first) and returns one cycle when ordering fails. A self-loop is a cycle of one node.
- Bad arrays throw, and the algorithm is listed in the catalog as `topological-sort`.

### 1.1.3: scalar math from Stride

- `InterpolationMath` ports Stride's `Lerp(double)`, `InverseLerp(double)`, `SmoothStep`, `SmootherStep` and `ExpDecay(double)` as `lerp`, `inverse-lerp`, `smooth-step`, `smoother-step` and `exp-decay`.
- `RangeMath` ports `Clamp(double)`, `Snap(double)` and `IsInRange(int)`.
- `BinaryMath` ports `NextPowerOfTwo`, `PreviousPowerOfTwo`, `AlignUp`, `AlignDown` and `IsAligned`.
- `AngleConversion` ports the eleven degree, radian, gradian and revolution conversions.
- `SrgbColor` ports `SRgbToLinear` and `LinearToSRgb`.
- An input with no answer (NaN, an empty range, a step of zero or less, a non-power-of-two alignment) throws instead of returning NaN or a wrapped number.
- No Stride package is referenced: the ported files name their source, and `THIRD-PARTY-NOTICES.md` carries the MIT notices.

### 1.1.2: circle arithmetic and the catalog

- `CircularArithmetic.WrapAdd(value, step, size)` and `CircularArithmetic.WrapDistance(from, to, size)` do modular arithmetic on any circle and refuse a size of zero or less.
- `AlgorithmAttribute`, `AlgorithmInfo` and `AlgorithmCatalog` describe every algorithm in plain words and find one by its kebab-case name.
- The package description and tags now name the catalog and the circle arithmetic.

### 1.1.0: nullable reference types

The package is now compiled with nullable reference types enabled, so consumers with nullable enabled see accurate annotations. No public signature changed:

- `QrEncoder.Encode(string text, QrErrorCorrectionLevel ecc)`: `text` is non-nullable. A null `text` still throws `ArgumentNullException`, now through `ArgumentNullException.ThrowIfNull`.
- `QrMatrix` members are unchanged and never return null.
- Internal lookup tables no longer hold null placeholders for the unused version 0.

## Credits

The scalar math in `InterpolationMath`, `RangeMath`, `BinaryMath`, `AngleConversion` and `SrgbColor` is ported from the Stride game engine through the Anointed fork (https://github.com/AnointedAutomation/stride), MIT License, Copyright (c) .NET Foundation and Contributors, Stride contributors, Silicon Studio Corp. See `THIRD-PARTY-NOTICES.md`.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
