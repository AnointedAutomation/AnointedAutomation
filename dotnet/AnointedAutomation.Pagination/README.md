# AnointedAutomation.Pagination

Jesus is King ✝️

Validated offset page requests and results, and keyset (cursor) continuation by sort key plus a unique tie-breaker,
with versioned round-trippable cursor tokens. No third-party dependencies.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Pagination.svg)](https://www.nuget.org/packages/AnointedAutomation.Pagination) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Pagination.svg)](https://www.nuget.org/packages/AnointedAutomation.Pagination)

## Installation

```bash
dotnet add package AnointedAutomation.Pagination
```

- Target framework: `net10.0`
- Dependencies: AnointedAutomation.Enums, AnointedAutomation.Logging

## Quick start

```csharp
using System;
using System.Collections.Generic;
using AnointedAutomation.Enums;
using AnointedAutomation.Pagination;

// Offset pages: validate a request and build a page from a caller-owned list.
OffsetPageRequest request = new OffsetPageRequest(pageNumber: 2, pageSize: 10, maxPageSize: 100);
IReadOnlyList<string> items = new List<string> { "eleven", "twelve" };
OffsetPage<string> page = OffsetPage<string>.Create(request, items, totalItems: 25);
Console.WriteLine(request.Offset);    // 10
Console.WriteLine(page.TotalPages);  // 3
Console.WriteLine(page.HasNextPage); // True

// Keyset pages: continue after a cursor by (sort key, id).
record Order(int Id, string Name);
List<Order> orders = new()
{
    new Order(1, "a"),
    new Order(2, "b"),
    new Order(3, "c")
};

KeysetCursor<int, int>? cursor = null;
KeysetPage<Order, int, int> first = KeysetPager.Page(
    orders,
    order => order.Id,
    order => order.Id,
    after: cursor,
    pageSize: 2,
    direction: SortDirection.Ascending);

cursor = first.NextCursor;
KeysetPage<Order, int, int> second = KeysetPager.Page(
    orders,
    order => order.Id,
    order => order.Id,
    after: cursor,
    pageSize: 2,
    direction: SortDirection.Ascending);

Console.WriteLine(second.Items.Count); // 1
Console.WriteLine(second.NextCursor);  // null (last page)

// Round-trip a cursor token.
KeysetCursor<int, int> original = new KeysetCursor<int, int>(sortKey: 3, id: 3, direction: SortDirection.Ascending);
string token = CursorCodec.Encode(original);
KeysetCursor<int, int> decoded = CursorCodec.Decode<int, int>(token, SortDirection.Ascending);
Console.WriteLine(decoded.SortKey); // 3
Console.WriteLine(decoded.Id);      // 3
```

## Public contract

Namespace: `AnointedAutomation.Pagination`.

| Type | Kind | Purpose |
|---|---|---|
| `SortDirection` | enum | `None = 0`, `Ascending = 1`, `Descending = 2`; `None` is rejected wherever a direction is read. Shared with `AnointedAutomation.Enums`. |
| `OffsetPageRequest` | sealed class | `pageNumber` (1-based, >= 1), `pageSize` (1..maxPageSize), `maxPageSize` (>= 1); computes `Offset` as `(long)(pageNumber - 1) * pageSize` with no overflow; `Limit` equals `PageSize`. |
| `OffsetPage<T>` | sealed class | `Create(request, items, totalItems)` validates and builds a page; `Items`, `PageNumber`, `PageSize`, `TotalItems`, `TotalPages`, `HasNextPage`, `HasPreviousPage`. |
| `KeysetCursor<TSortKey, TId>` | sealed class | A boundary of `(sort key, id, direction)`; `TSortKey : IComparable<TSortKey>`, `TId : IComparable<TId>`. |
| `CursorCodec` | static class | `Encode(cursor)` → base64url token without padding; `Decode(token, expectedDirection)` → cursor. |
| `CursorFormatException` | sealed class | Thrown by `Decode` on malformed or incompatible tokens; `: FormatException`. |
| `KeysetPage<T, TSortKey, TId>` | sealed class | `Items` and `NextCursor` (null on the last page). |
| `KeysetPager` | static class | `IsAfter(sortKey, id, cursor)` and `Page(orderedSource, sortKey, id, after, pageSize, direction)`. |

## Ordering and data-change behavior

Keyset pages require records ordered by (sort key, id) in the page direction, with a unique id. The next page holds
records strictly after the cursor's (sort key, id). Records sharing a sort key appear exactly once across a stable
dataset.

When data changes between pages:

- Inserted rows before the cursor are skipped (they sort before the cursor and are never revisited).
- Deleted rows never duplicate others (the cursor boundary still moves forward).
- Offset pages can shift and repeat (offsets are computed from page numbers, not stable keys).
- Keyset pages cannot repeat or skip a stable record because the cursor pins a position.

## Failure behavior

Invalid input throws at once, naming the parameter and the bad value:

| Exception | When |
|---|---|
| `ArgumentNullException` | `OffsetPageRequest`/`KeysetCursor`/`OffsetPage.Create`/`KeysetPager.Page` gets a null argument. |
| `ArgumentOutOfRangeException` | `pageNumber` < 1, `pageSize` < 1 or > `maxPageSize`, `maxPageSize` < 1; `totalItems` < 0; `pageSize` < 1 in `KeysetPager.Page`. |
| `ArgumentException` | `items.Count` > `PageSize`; the page extends past `totalItems`; a non-final page is short. |
| `InvalidOperationException` | `KeysetPager.Page` sees an out-of-order or duplicate (sort key, id) pair. |
| `CursorFormatException` | `CursorCodec.Decode` gets bad base64url, bad JSON, a missing/wrongly-typed field, `v` != 1, or a direction different from the requested one. |

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
