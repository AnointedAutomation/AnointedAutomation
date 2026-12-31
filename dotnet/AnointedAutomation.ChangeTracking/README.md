# AnointedAutomation.ChangeTracking

Jesus is King ✝️

Track object mutations against detached JSON snapshots. Capture a baseline when the tracker is created, record ordered
change sets at each checkpoint with RFC 6901 JSON Pointer paths, change kinds and old and new values, and compare the
current object against the baseline. Comparison uses `AnointedAutomation.Diffing`; this package holds no diff logic.

## Installation

```bash
dotnet add package AnointedAutomation.ChangeTracking
```

- Target framework: `net10.0`
- Dependencies: `AnointedAutomation.Diffing`, `AnointedAutomation.Logging`

## Quick start

```csharp
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.ChangeTracking;

public sealed class Order
{
    public decimal Total { get; set; }
}

Order order = new Order { Total = 10m };
ChangeTrackingOptions options = new ChangeTrackingOptions(
    new JsonSerializerOptions(),
    new Dictionary<string, string>(),
    TimeProvider.System);
ChangeTracker<Order> tracker = new ChangeTracker<Order>(order, options);

order.Total = 12m;
ChangeSet set = tracker.Checkpoint();
// set.Sequence is 1, set.Changes has one Updated entry at /Total: old 10, new 12.

IReadOnlyList<ChangeEntry> sinceBaseline = tracker.GetChangesSinceBaseline();
```

## API overview

| Type | Kind | Purpose |
|---|---|---|
| `ChangeTrackingOptions` | sealed class | `ChangeTrackingOptions(JsonSerializerOptions serializerOptions, IReadOnlyDictionary<string, string> collectionKeys, TimeProvider timeProvider)`. `collectionKeys` maps a JSON Pointer pattern (with `*` for array indexes) to the key property name; pass an empty dictionary for none. The tracker copies `serializerOptions` and sets `MaxDepth` to 64 and `ReferenceHandler` to null on the copy. |
| `ChangeTracker<T>` | sealed class | `ChangeTracker(T target, ChangeTrackingOptions options)` captures the baseline at once. `Checkpoint()` diffs the previous checkpoint snapshot (initially the baseline) against now, appends a `ChangeSet` with the next sequence number (starting at 1) and the `TimeProvider` time, and returns it; an empty set is still recorded. `GetChangesSinceBaseline()` diffs the baseline against now without recording. `History` is the recorded change sets in order. |
| `ChangeSet` | sealed class | One recorded change set: `long Sequence`, `DateTimeOffset CapturedAt` and `IReadOnlyList<ChangeEntry> Changes` ordered by path. |
| `ChangeEntry` | sealed class | One change: `string Path` (RFC 6901 JSON Pointer), `ChangeKind Kind`, `JsonNode? OldValue` and `JsonNode? NewValue`, both detached clones. |
| `ChangeKind` | enum | `Unknown` is unset; `Added`, `Removed`, `Updated` map from the Diffing kinds Added, Removed and Changed. |
| `UnsupportedSnapshotException` | sealed class | The snapshot failed because the target has a cycle, exceeds the 64-level depth limit or holds a type JSON cannot serialize (for example a delegate). Carries the serializer exception as `InnerException`. |

## Behavior

- **Detached snapshots.** A snapshot is `JsonSerializer.SerializeToNode(target, options)` with `MaxDepth` 64 and
  `ReferenceHandler` null. The baseline and each checkpoint snapshot are independent JSON trees, so later edits to the
  object cannot alter them. Old and new values in change entries are `DeepClone()`d.
- **Paths.** Paths are RFC 6901 JSON Pointers such as `/Total`, `/Ship/City` or `/Lines/2`. Arrays use positional
  indexes in this version; keyed collection paths from `collectionKeys` arrive in a later release. Each change set is
  ordered by path in ordinal order.
- **Comparison.** All comparison is delegated to `AnointedAutomation.Diffing` (`JsonDiffer.Diff`); this package
  implements no diff algorithm.
- **Memory.** Each recorded change set stores only the changed values, not full snapshots. The tracker holds two
  snapshots: the baseline and the last checkpoint snapshot.

## Failure behavior

- `ArgumentNullException`: `target`, `options`, `serializerOptions`, `collectionKeys`, `timeProvider`, `path` or
  `changes` is null.
- `ArgumentException`: a `ChangeEntry` has `ChangeKind.Unknown`, or a `ChangeSet` changes list holds a null entry.
- `ArgumentOutOfRangeException`: a `ChangeSet` sequence is less than 1.
- `UnsupportedSnapshotException`: the target has a cycle, exceeds the depth limit, or holds a type that JSON cannot
  serialize (such as a delegate). The snapshot failure is logged with `LogMessage.Error` and the type name before the
  exception is thrown.
- Invalid input throws at once; there are no fallback values.

## Release notes

### 1.0.0

- Initial release: `ChangeTracker<T>`, `ChangeTrackingOptions`, `ChangeSet`, `ChangeEntry`, `ChangeKind` and
  `UnsupportedSnapshotException`.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.
