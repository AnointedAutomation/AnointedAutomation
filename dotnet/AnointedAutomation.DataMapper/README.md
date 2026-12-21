# AnointedAutomation.DataMapper

Jesus is King ✝️

Map source fields to target schemas with explicit transforms: declare field mappings (source path to target path, with required flags, explicit defaults and converters) and map JSON records, single or batch, into new target records with precise per-field errors; the source is never changed.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.DataMapper.svg)](https://www.nuget.org/packages/AnointedAutomation.DataMapper) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.DataMapper.svg)](https://www.nuget.org/packages/AnointedAutomation.DataMapper)

## Installation

```bash
dotnet add package AnointedAutomation.DataMapper
```

- Target framework: `net10.0`
- Dependencies: none

Namespace: `AnointedAutomation.DataMapper`.

## What is inside

| Type | Purpose |
|---|---|
| `FieldMapping` | Immutable field mapping from source path to target path, with optional required flag, default value, and converter. |
| `IValueConverter` | Interface for custom value converters. |
| `ConversionResult` | Result of a value conversion (success with value, or failure with reason). |
| `DataMap` | Validated, immutable collection of field mappings. |
| `DataMapDefinitionException` | Exception thrown when a data map definition contains errors. |
| `RecordMapper` | Static class for mapping JSON records (single or batch). |
| `MapResult` | Result of a mapping operation (target object and errors). |
| `MapError` | Error that occurred during mapping (row, source path, target path, code, message). |

## Quick start

```csharp
using AnointedAutomation.DataMapper;
using System.Text.Json.Nodes;

// Define field mappings
FieldMapping[] mappings =
{
    FieldMapping.Create("user.id", "id").Required(),
    FieldMapping.Create("user.name", "fullName"),
    FieldMapping.Create("user.email", "contact.email").Required(),
    FieldMapping.Create("items[].sku", "lines[].code"),
    FieldMapping.Create("items[].qty", "lines[].quantity").WithDefault(1),
    FieldMapping.Create("metadata.created", "createdAt").WithConverter(new IsoDateConverter())
};

DataMap map = DataMap.Create(mappings);

// Map a single record
JsonObject source = JsonNode.Parse("""{"user":{"id":42,"name":"Alice","email":"alice@example.com"},"items":[{"sku":"A1","qty":3},{"sku":"B2"}],"metadata":{"created":"2026-01-15T10:30:00Z"}}""")!.AsObject();
MapResult result = RecordMapper.Map(map, source);

if (result.Success)
{
    JsonObject target = result.Target!;
    // target: {"id":42,"fullName":"Alice","contact":{"email":"alice@example.com"},"lines":[{"code":"A1","quantity":3},{"code":"B2","quantity":1}],"createdAt":"2026-01-15T10:30:00Z"}
}
else
{
    foreach (MapError error in result.Errors)
    {
        // handle error
    }
}

// Map a batch
IReadOnlyList<JsonObject> sources = new[] { source, anotherSource };
IReadOnlyList<MapResult> batchResults = RecordMapper.MapBatch(map, sources);
```

## Failure behavior

Source values fall into these cases:

| Case | Behavior |
|---|---|
| **Absent** (path not found) | Uses the mapping's explicit default if declared; otherwise, error `missing` if `Required()`, else the target is not written. |
| **JSON null** | Writes `null` to target; error `null-required` if `Required()`. |
| **Malformed** (non-object where an object is needed or non-array at `[]`) | Error `shape-mismatch`. |
| **Converter failure** | Error `conversion-failed` with the converter's reason. |

A default is only what the caller declared; the library invents none.

Definition errors (duplicate target, parent/child targets, mismatched `[]` counts, invalid path syntax) throw `DataMapDefinitionException` from `DataMap.Create` with all problems.

Values are copied with `JsonNode.DeepClone()`; the source object is never modified. A batch keeps going after a failed row; each error carries the 0-based row index. A row with any error has `Target == null`.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)