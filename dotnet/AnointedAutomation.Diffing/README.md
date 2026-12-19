# AnointedAutomation.Diffing

Jesus is King ✝️

Structured differences for text, JSON and plain .NET objects, for a review UI the caller builds. Text diffs report
line changes with positions. JSON diffs report JSON Pointer paths and distinguish a missing key from a null value.
Objects are compared through cycle-safe JSON serialization. Pure, synchronous, in-memory, with no third-party dependencies.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Diffing.svg)](https://www.nuget.org/packages/AnointedAutomation.Diffing) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Diffing.svg)](https://www.nuget.org/packages/AnointedAutomation.Diffing)

## Installation

```bash
dotnet add package AnointedAutomation.Diffing
```

- Target framework: `net10.0`
- Dependencies: AnointedAutomation.Algorithms

## Quick start

```csharp
using System.Collections.Generic;
using System.Text.Json.Nodes;
using AnointedAutomation.Diffing;

JsonNode? before = JsonNode.Parse("{\"a\":1,\"b\":2}");
JsonNode? after = JsonNode.Parse("{\"a\":1,\"b\":3}");

IReadOnlyList<JsonChange> changes = JsonDiffer.Diff(
    before,
    after,
    new JsonDiffOptions(new Dictionary<string, string>(StringComparer.Ordinal)));

// One change: /b changed from 2 to 3.
```

Text compares line by line:

```csharp
using AnointedAutomation.Diffing;

IReadOnlyList<LineChange> lines = TextDiffer.Diff(
    "a\nb\nc",
    "a\nx\nc",
    NewlineMode.Normalize,
    10);

// One change: line 2 removed ("b") and line 2 added ("x").
```

Objects compare through cycle-safe serialization:

```csharp
IReadOnlyList<JsonChange> objectChanges = ObjectDiffer.Diff(
    new { Name = "a" },
    new { Name = "b" },
    new JsonDiffOptions(new Dictionary<string, string>(StringComparer.Ordinal)),
    10);
```

## API overview

| Type | Kind | Purpose |
|---|---|---|
| `TextDiffer` | static class | `IReadOnlyList<LineChange> Diff(string before, string after, NewlineMode mode, int maxEdits)` reports added and removed lines with 1-based line numbers. |
| `NewlineMode` | enum | `None` is unset; `Normalize` treats `\r\n` and `\r` as `\n`; `Exact` splits on `\n` only and keeps `\r` in line text. |
| `LineChange` | sealed class | One line change: `ChangeKind Kind` (Added or Removed), `int? BeforeLine`, `int? AfterLine`, `string Text`. |
| `JsonDiffer` | static class | `IReadOnlyList<JsonChange> Diff(JsonNode? before, JsonNode? after, JsonDiffOptions options)` reports changes by JSON Pointer path. |
| `JsonDiffOptions` | sealed class | `JsonDiffOptions(IReadOnlyDictionary<string, string> arrayKeysByPointer)` maps a JSON Pointer pattern to an array key property. |
| `JsonChange` | sealed class | One JSON change: `string Path`, `ChangeKind Kind`, `bool BeforeExists`, `JsonNode? Before`, `bool AfterExists`, `JsonNode? After`. |
| `ObjectDiffer` | static class | `IReadOnlyList<JsonChange> Diff(object? before, object? after, JsonDiffOptions options, int maxDepth)` compares .NET objects through cycle-safe JSON serialization; `maxDepth` must be one or greater. |
| `ChangeKind` | enum | `None`, `Added`, `Removed`, `Changed`. |

## Failure behavior

Caller programming errors throw at the public boundary: a null argument throws `ArgumentNullException`, and an invalid
definition (a negative bound, a zero `maxDepth`, a duplicate or missing array key) throws `ArgumentException`. Problems in caller data are
returned as findings, never thrown. There are no fallback values: a value the caller did not give is `null`, never `0`
or an invented default. The library has no `try`/`catch`, no I/O, no clock reads, no reflection and no static mutable
state.

## Release notes

### 1.0.0

- Initial release: `TextDiffer`, `JsonDiffer` and `ObjectDiffer` with the `JsonChange`, `LineChange`, `ChangeKind`,
  `NewlineMode` and `JsonDiffOptions` types.
- Bounded Myers diff for text and sequences, with an `ArgumentException` when the edit bound is exceeded.
- JSON Pointer paths that distinguish a missing key from a null value, ordered and keyed arrays, and decimal
  comparison of numbers.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
