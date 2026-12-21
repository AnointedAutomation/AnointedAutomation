# AnointedAutomation.Serialization

Jesus is King ✝️

Shared serialization helpers for .NET 10. No MongoDB dependency (the BSON pieces live in `AnointedAutomation.Repository.Mongo`).

- `AnointedAutomation.Serialization.Naming.NamingRules`: `ToCamel`, `ToCamelJson`, `ToPascal`, `ToSnake`, and the hybrid rule (`IsCamelMember` / `ToHybrid`: value-type, enum and struct members camelCase, reference-type members PascalCase).
- `AnointedAutomation.Serialization.SystemTextJson`: `JsonCasingConvention`, `UtcDateTimeJsonConverter`, `JsonPresets` (shared read-only option sets) and `AnointedJson.ConfigureApi` (one call for MVC and Minimal API hosts).
- `AnointedAutomation.Serialization.Newtonsoft`: `TolerantEnumConverter`, `StringOrBoolConverter`, `DateFormatConverter`, `NullOnErrorConverter`.
- `AnointedAutomation.Serialization.Json`: lenient `JsonElement` readers (`JsonElementExtensions`, `ResponseJson`).

```csharp
builder.Services.AddControllers().AddJsonOptions(o => AnointedJson.ConfigureApi(o.JsonSerializerOptions));
builder.Services.ConfigureHttpJsonOptions(o => AnointedJson.ConfigureApi(o.SerializerOptions));
```

- Target framework: `net10.0`
- Dependencies: `Newtonsoft.Json`, `AnointedAutomation.Logging` (`NullOnErrorConverter` logs each value it drops)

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
