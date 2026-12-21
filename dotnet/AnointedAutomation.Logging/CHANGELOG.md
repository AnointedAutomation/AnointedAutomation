# Changelog: AnointedAutomation.Logging

## Unreleased

Keep the existing LogMessage and LogSource factories, including the four named property slots and caller metadata. Category loggers now also accept one typed tuple through a shorter overload for each level. Existing calls require no migration.

Per roku674 on #1739 (2026-12-20), AA0019 checks for a shorter overload of at most seven parameters across partial declarations. LogSource accepts a typed property with or without an exception. Static Critical, Error and Warning already have short message and exception overloads in LogMessage.cs. No rule exemptions are required.

## 3.0.0 (breaking)

Reference-type members of `LogMessage` are PascalCase, following the Anointed hybrid casing rule (value types camelCase, reference types PascalCase). The serialized names follow the members and are NOT pinned (owner decision 2026-11-30): the wire and storage names change too, so every consumer that reads raw logs must switch to the new field names.

Source-breaking renames (rename the call sites; the compiler lists them all):

- `LogMessage.localOperationName`, `message`, `messageSource`, `exceptionType`, `callerMemberName`, `callerFilePath`, `category`, `storeSlug`, `properties` and `structuredProperties` are now `LocalOperationName`, `Message`, `MessageSource`, `ExceptionType`, `CallerMemberName`, `CallerFilePath`, `Category`, `StoreSlug`, `Properties` and `StructuredProperties`.
- `LogMessageEventArgs.log` is now `Log`.
- The static factory `LogMessage.Message(...)` (all overloads) is now `LogMessage.General(...)`: C# cannot declare a property and a method with the same name, and the `Message` property is the one that matters on the wire. `LogMessage.General` still produces `MessageType.Message`.
- Unchanged (value types): `id`, `messageType`, `timeStamp`, `callerLineNumber`. Constructors, the other factories, `LogSource`, `LogStoreCapture` and `LogStoreThrottle` are unchanged.
- Binary breaking: code compiled against 2.x calls the old accessor names, so every package that logs through `LogMessage` must be rebuilt against 3.0.0.

Serialization (the wire and storage names change):

- Nothing pins the old lowercase names: no `[JsonPropertyName]`, no `[DataContract]` / `[DataMember]`, no BSON class map. Before this release the lowercase names came from the C# member names themselves, so they now change with the members.
- Names under the hybrid rule (value types camelCase, reference types PascalCase): `LocalOperationName`, `Message`, `MessageSource`, `ExceptionType`, `CallerMemberName`, `CallerFilePath`, `Category`, `StoreSlug` and `Properties` are PascalCase; `id`, `messageType`, `timeStamp` and `callerLineNumber` stay camelCase (`_id` in MongoDB). Plain System.Text.Json, the hybrid `JsonCasingConvention`, Newtonsoft.Json with the default resolver, the MongoDB driver defaults and `HybridElementNameConvention` all write exactly these names.
- A camelCase naming policy (System.Text.Json `JsonSerializerDefaults.Web`, Newtonsoft.Json `CamelCasePropertyNamesContractResolver`) writes every name camelCase, `message` and so on, as before.
- `StructuredProperties` stays `[JsonIgnore]` for System.Text.Json (in memory only; `Properties` holds the same values as JSON). Newtonsoft.Json and the MongoDB driver still write it, as before.
- Consumers reading raw logs must switch to the new field names, and stored documents written under the old lowercase names no longer match.
- Tests in `AnointedAutomation.Repository.Mongo.Tests` (`LogMessageWireNamesTests`) assert the exact names for System.Text.Json (plain, camelCase policy, hybrid), Newtonsoft.Json (default and camelCase resolver) and BSON (driver defaults and `HybridElementNameConvention`), plus round trips.
