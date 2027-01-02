# AnointedAutomation.Filtering

Jesus is King ✝️

Typed filter trees and multi-column sort expressions for .NET with no dependencies: register fields by name with selector expressions, build and validate filter trees, and apply stable multi-key sorting to `IQueryable` sources.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Filtering.svg)](https://www.nuget.org/packages/AnointedAutomation.Filtering) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Filtering.svg)](https://www.nuget.org/packages/AnointedAutomation.Filtering)

## Installation

```bash
dotnet add package AnointedAutomation.Filtering
```

- Target framework: `net10.0`
- Dependencies: AnointedAutomation.Enums

## Quick start

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using AnointedAutomation.Enums;
using AnointedAutomation.Filtering;

public sealed class Person
{
    public int Id { get; set; }
    public string Name { get; set; }
    public int Age { get; set; }
}

List<Person> people = new()
{
    new Person { Id = 1, Name = "Alice", Age = 30 },
    new Person { Id = 2, Name = "Bob", Age = 25 },
    new Person { Id = 3, Name = "Charlie", Age = 30 },
    new Person { Id = 4, Name = "Diana", Age = 25 }
};

// Register the fields callers may sort on.
FieldRegistry<Person> registry = new FieldRegistry<Person>();
registry.Register("id", person => person.Id);
registry.Register("name", person => person.Name);
registry.Register("age", person => person.Age);

// Sort by age descending, then name ascending; ties keep source order.
SortApplier<Person> applier = new SortApplier<Person>(registry);
IOrderedQueryable<Person> ordered = applier.Apply(
    people.AsQueryable(),
    new List<SortKey>
    {
        new SortKey("age", SortDirection.Descending),
        new SortKey("name", SortDirection.Ascending)
    });

foreach (Person person in ordered)
{
    Console.WriteLine(person.Age + " " + person.Name);
}
// 30 Alice
// 30 Charlie
// 25 Bob
// 25 Diana
```

## Public contract

Namespace: `AnointedAutomation.Filtering`.

| Type | Kind | Purpose |
|---|---|---|
| `FieldRegistry<T>` | sealed class | Registers sortable/filterable fields by name with selector expressions; only `string`, `int`, `long`, `decimal`, `double`, `bool`, `DateTime`, `DateTimeOffset`, `Guid`, enums and their `Nullable<>` are supported. |
| `SortKey` | sealed class | One sort key: a registered field name and a `SortDirection`. |
| `SortApplier<T>` | sealed class | `Apply(source, keys)` orders an `IQueryable<T>` by registered fields using `OrderBy`/`ThenBy` expression trees; ties keep source order. |
| `FilterValidationException` | sealed class | Thrown when a sort tree references an unknown field; carries every error found. |
| `ValidationError` | sealed class | One error: `Path`, `Field`, `Kind` and `Message`. |

## Sorting

`SortApplier<T>.Apply` orders the source by the keys in the order they are supplied:

- The first key uses `Queryable.OrderBy` or `Queryable.OrderByDescending`.
- Each subsequent key uses `Queryable.ThenBy` or `Queryable.ThenByDescending`.
- LINQ to Objects sorts are stable, so records that tie on every key keep their source order.

Failure behavior:

| Exception | When |
|---|---|
| `ArgumentNullException` | `source`, `keys`, or any element of `keys` is null; the registry is null. |
| `ArgumentException` | `keys` is empty, or a field appears more than once. |
| `FilterValidationException` | A key names a field that was not registered; `Kind` is `UnknownField`. |

Unknown fields are rejected at once; no sort is applied. Field names are ordinal and case-sensitive.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
