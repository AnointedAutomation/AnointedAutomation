# Changelog: AnointedAutomation.Logging

## Next release (breaking namespace rename, ApiLogShipper)

Breaking:

- The namespace `AnointedAutomation.Optimization.Logging` is now `AnointedAutomation.Logging`, matching the package
  id. Replace `using AnointedAutomation.Optimization.Logging;` with `using AnointedAutomation.Logging;`. Type names,
  members and the wire format are unchanged. Every package in this repo is updated in the same change; consumers
  must update their `using` lines and any `aa0005.logger_methods` entries.

Added:

- `ApiLogShipper` and `ApiLogShipperOptions`: ships `LogMessage` entries to the Anointed log ingest
  (`POST {BaseUrl}/api/client/logs`, `x-client-api-key`). Bounded drop-oldest queue that never blocks a logging
  call, `LogStoreThrottle` repeat suppression, optional `Redact` hook, batches of up to 500 every 5 s or early,
  10 s POST limit, one retry layer with 10/20/40/60 s backoff for 408, 429, 5xx, network errors and timeouts, 400/413
  batches dropped and written once to standard error, 401/403 reported once at Critical while retrying at the max
  backoff, no feedback loop (own faults go to standard error; logs on the send flow are never queued), final flush
  on `StopAsync`. BCL only, no hosting dependency: `Start(CancellationToken)` and `StopAsync(TimeSpan)`. Replaces the
  per-app senders (Free Agents supervisor, MartClub, AnimalDander).
- `LogMessage.OperationScope(string)` and `LogMessage.OperationPropertyKey`: an async-flow operation scope;
  `ApiLogShipper` sends its value as the operation.

## Unreleased

Caller names on .NET are read through `DiagnosticMethodInfo` instead of `StackFrame.GetMethod`, so apps published trimmed or with NativeAOT no longer get IL2026 and IL3002 warnings from `LogMessage`. Operation names are unchanged; a method with no declaring type is named by its assembly instead of its module. .NET Framework 4.7.2 is unchanged.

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
