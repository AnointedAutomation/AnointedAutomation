# AnointedAutomation.Serialization

Jesus is King ✝️

Shared serialization helpers for .NET 10. No MongoDB dependency (the BSON pieces live in `AnointedAutomation.Repository.Mongo`).

- `AnointedAutomation.Serialization.Naming.NamingRules`: `ToCamel`, `ToCamelJson`, `ToPascal`, `ToSnake`, and the hybrid rule (`IsCamelMember` / `ToHybrid`: value-type, enum and struct members camelCase, reference-type members PascalCase).
- `AnointedAutomation.Serialization.SystemTextJson`: `JsonCasingConvention`, `UtcDateTimeJsonConverter`, `JsonPresets` (shared read-only option sets) and `AnointedJson.ConfigureApi` (one call for MVC and Minimal API hosts).
- `AnointedAutomation.Serialization.Newtonsoft`: `TolerantEnumConverter`, `StringOrBoolConverter`, `DateFormatConverter`, `NullOnErrorConverter`.
- `AnointedAutomation.Serialization.Json`: lenient `JsonElement` readers (`JsonElementExtensions`, `ResponseJson`).
- `AnointedAutomation.Serialization.Wire`: the wire boundary, a lossless vendor key mapper (`WireBoundary`, `WireKeyMapper`, `WireProfile`, `WireStamp`), see below.

```csharp
builder.Services.AddControllers().AddJsonOptions(o => AnointedJson.ConfigureApi(o.JsonSerializerOptions));
builder.Services.ConfigureHttpJsonOptions(o => AnointedJson.ConfigureApi(o.SerializerOptions));
```

- Target framework: `net10.0`
- Dependencies: `Newtonsoft.Json`, `AnointedAutomation.Logging` (`NullOnErrorConverter` logs each value it drops)

## Wire boundary (2.1.0)

`WireBoundary` is the one place a vendor's JSON enters and leaves. `Inbound` rewrites every object key to Anointed casing and returns a `WireStamp`; `Outbound` restores the vendor's exact keys from that stamp. Nothing matches keys case-insensitively.

```csharp
WireProfile profile = new WireProfile("Amazon", WireStyle.Pascal,
    new Dictionary<string, string> { { "Asin", "ASIN" } },   // Anointed key -> the vendor's irregular key
    new List<string> { "attributes" });                       // objects whose keys are data, not field names
WireResult inbound = WireBoundary.Inbound(profile, utf8Json);
JsonNode vendorAgain = WireBoundary.Outbound(profile, inbound.Data, inbound.Stamp);   // same keys as the vendor sent
WireOrderDto dto = WireBoundary.Deserialize<WireOrderDto>(profile, utf8Json);        // typed DTOs: WireBoundary.OptionsFor(profile)
```

Rules:

- A key's casing follows the value it holds: object, array, string and null are references (PascalCase); number, bool and an ISO-8601 date string are values (camelCase).
- Words split on `_`, `-` and `.`, on a lower to upper change, and where an acronym ends (`SKUList` is `SKU` and `List`). Digits stay with their word. An acronym renders as one word (`SKU` becomes `Sku`).
- `WireKeyMapper.ToVendor` renders an Anointed key in the profile's `WireStyle` (`Camel`, `Pascal`, `Snake`, `ScreamingSnake`, `Kebab`, `Dotted`); `KeyExceptions` win over the style.
- A vendor key the profile cannot reproduce is recorded in the `WireStamp` by JSON Pointer, so `Outbound` restores it byte for byte.
- Opaque objects keep their keys verbatim (data keys such as ids, `black gray`). Opaque paths: `""` the root object, `*` any key, `[]` any array element, `**` every object. Keys that look like data (digits first, spaces, an ObjectId, a GUID) are opaque automatically. Values below an opaque object are still mapped.
- Keys starting with `~` or `$`, and a second key that would collide with an earlier Anointed key, are escaped with a leading `~` and restored on the way out.
- Typed DTOs: `OptionsFor(profile)` is case-sensitive, takes each member's wire name from the profile, and throws `InvalidOperationException` for a member with `[JsonPropertyName]` or two members that render to one vendor key. One cached options instance per profile name.
- A document that is a bare `null` has no keys to map and `Inbound` throws `JsonException`.

## Nullable reference types (2.0.0)

The package is compiled with nullable reference types enabled. API nullability changes, which can surface new warnings in consumers that have nullable enabled:

- Every `JsonElement` reader that can miss returns `string?`: `GetStringOrNull`, `GetNonEmptyStringOrNull`, `GetNonBlankStringOrNull`, `GetTrimmedStringOrNull`, `GetStringOrNumberStringOrNull`, `GetNonBlankStringOrNumberStringOrNull`, `GetStringOrRawTextOrNull`, `GetScalarTextOrNull`, `GetStringOrToString`, `GetFirstNonBlankStringOrNull`, `AsStringOrRawTextOrNull` and both `RawTextOrNull` overloads. The `...OrEmpty` readers still return a non-null `string`.
- `GetPathOrDefault` and `GetFirstNonBlankStringOrNull` accept a null `params` array (the former returns the element, the latter null); `ParseIntLeading`, `ResponseJson.TryParse` and `ResponseJson.IsNotJson` accept a null `string?` and treat it as not JSON or no number.
- `NamingRules.ToCamel`, `ToCamelJson`, `ToPascal`, `ToSnake` and `ToHybrid` take `string?` and are annotated `[NotNullIfNotNull]`, so a non-null name still gives a non-null result. `IsPureCasingVariant` takes `string?`.
- `StringOrBoolConverter.Parse` and `TolerantEnumConverter.Parse(Type, string?)` / `Parse<T>(string?)` take a nullable text and return null for unknown text, as before.
- The Newtonsoft converters' `ReadJson` and `WriteJson` overrides match `JsonConverter` (`object? existingValue`, `object? value`), and `ReadJson` returns `object?`.
- `StringOrBoolConverter.ReadJson` now throws `JsonSerializationException` for a boolean token with no value (previously a `NullReferenceException`), and `TolerantEnumConverter` throws `InvalidOperationException` if an enum field has no value (cannot happen for a real enum).

## License

MIT. `DateFormatConverter` and `NullOnErrorConverter` are derived from [ShopifySharp](https://github.com/nozzlegear/ShopifySharp) (Copyright (c) 2015 Joshua Harms, MIT).
