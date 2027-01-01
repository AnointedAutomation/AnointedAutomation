# Changelog: AnointedAutomation.Repository.Mongo

## Unreleased

- Add `MongoProviderCapabilities` and its `ProviderCapabilityMatrix` on `AnointedAutomation.Repository.Relational`, declaring each cross-provider conformance capability as supported or unsupported with a reason.

## 6.2.0

`User.timeOnline` and `IPInfo.timeOnline` are stored as whole seconds in an Int64 instead of the default driver string ("hh:mm:ss"), so a duration is a number (#1717).

- `BsonClassMapRegistrar.RegisterUserClassMaps` sets the `User.timeOnline` member serializer to `TimeSpanSerializer(BsonType.Int64, TimeSpanUnits.Seconds)`.
- A new `IPInfo` class map (`AutoMap`, `SetIgnoreExtraElements(true)`) uses the same serializer for `IPInfo.timeOnline`.
- No global `TimeSpan` serializer is registered, so other consumers' `TimeSpan` fields keep the driver default.
- Legacy string values still deserialize through the driver's `TimeSpanSerializer`, and `BsonClassMapRegistrarTests` proves it (`User_TimeOnline_ReadsLegacyString`). Stored documents keep their value until the data migration converts them.

## 6.1.0

Additive gateway operations. Every new `IMongoHelper` member has a default interface body, `MongoHelper` runs it through its durability policy and topology check, and `DelegatingMongoHelper` forwards it, so existing implementers and callers compile unchanged.

- `DropIndexIfExistsAsync(collection, indexName, token)`: drops a typed index by name when it exists and returns `false` when the index (or its collection) was not present. A missing index or collection logs a warning with the namespace and index name.
- `CollectionExistsAsync(collection, token)`: returns whether the named collection exists.
- `ReplaceDocumentAsync(collection, filter, document, isUpsert, token)`: replaces the matching document, or inserts it when `isUpsert` is true and nothing matches.
- `DistinctAsync(collection, field, filter, token)`: distinct values of a field for the filter, with a cancellation token.
- `MongoOncePerDatabase.RunAsync(scope, IMongoHelper, work)`: runs setup work once per scope and the helper's `DbName`, keyed by the helper at call time (`RunAsync` overload alongside the existing database-name overload).

## 6.0.0 (breaking)

- Replace GetAllDocumentsAsync and MongoRepository&lt;TDoc&gt;.GetAllAsync with repeated GetPagedAsync calls using a stable sort. For IDs only, page with GetDocumentIdsPageAsync.
- Change the named update argument from `document` to `updateDefinition` on UpdateDocumentAsync.
- Handle streaming argument errors at the call site. Database work remains deferred until enumeration.

## 5.3.0 (breaking)

One implementation of the shared BSON accessors (#798). `AnointedAutomation.Optimization.BsonMap` and `Bson.BsonValueExtensions` carried the same 18 null-safe readers; the copies are gone and `BsonMap` is the only one. The package now references `AnointedAutomation.Optimization` and the behaviour is the one the Repository.Mongo tests already pinned (range-checked narrowing, exact Int64 rendering above 2^53, `BsonNull` never rendered as text, invariant string parsing).

- Removed from `BsonValueExtensions` (now `using AnointedAutomation.Optimization;`): `Has`, `GetStringOr`, `GetStringOrNull`, `GetIntOr`, `GetLongOr`, `GetDoubleOr`, `GetBoolOr`, `GetDateTimeOr`, `GetNullableDateTime`, `GetTrimmedStringOrNull` (both overloads), `GetNumberAsStringOrNull`, `GetDoubleCoercedOr`, `GetDoubleCoercedOrNull`, `GetBoolCoercedOrNull`, `AsStringOrNull`, `AsInt64Or`, `AsBooleanOr`, `AsNullableUtcDateTime`.
- Kept, still in `AnointedAutomation.Repository.Mongo.Bson.BsonValueExtensions`: `GetValueOrNull`, `GetPath`, `PickFirstNonNull`, `GetFirstPresent`, `GetNonEmptyStringOrNull`, `GetStringFromPathsOrEmpty`, `GetIntegralInt64Or`, `GetIntegralInt32Or`, `GetInt64TruncOr`, `GetInt64FromPathsOr`, `GetFiniteDoubleCoercedOrNull`, `AsStringStrictOrNull`, `AsInt64TruncOr`, `AsIntegralOrNumericStringInt64Or`, `AsNullableInt32Trunc`, `AsInt64OrGidTailOrNull`, `AsIntegralOrGidTailInt64OrNull`, `AsQuantityInt32OrNull`.
- No forwarding wrappers or `[Obsolete]` shims: add the Optimization import and call the same method names.

## 5.2.0

Generic operations a database gateway needs, additive. Same shape as 5.1.0: every new `IMongoHelper` member has a default interface body, `MongoHelper` implements it through its durability policy and topology check, and `DelegatingMongoHelper` forwards it, so existing implementers and callers compile unchanged. An implementer that routes writes elsewhere (a queue, a journal) overrides `TryInsertAsync` and keeps the `MongoDurabilityPolicy` with the queued write.

- `TryInsertAsync(collection, document, MongoDurabilityPolicy, token)`: an insert with a write concern and journal flag for that one operation (for example `w: 1` plus `j: true`), applied on top of the collection's own policy. A duplicate key is logged as a warning and returned as `false`.
- `EnsureIndexRecreatingOnConflictAsync` and `EnsureIndexesRecreatingOnConflictAsync`: create typed indexes and, when a same-named index has another definition (`IndexOptionsConflict` or `IndexKeySpecsConflict`), drop it by name and create the new one. `EnsureIndexAsync` still throws on a conflict.
- `CreateCollectionAsync(collection, MongoBlockCompressor, token)`: creates a missing collection with the `zstd`, `snappy` or `zlib` WiredTiger block compressor (`None` is the unset value 0 and is rejected; `ServerDefault` passes none). An existing collection is left alone and losing a creation race is not an error. Returns whether this call created it.
- `MongoOncePerDatabase`: runs setup work once per (scope, database name) for the life of the process, for helpers whose database is only known at use time. Concurrent first callers share one run (a `Lazy<Task>` per key); a failed run is dropped from the table, logged, and runs again on the next call.
- `MongoLeasedQueueBase<TJob, TStatus>`: the primitives of a leased work queue over `IMongoHelper` (atomic claim of a queued or lease-expired job, batch claim, lease and attempt updates, reclaim of lapsed jobs).
- Per-operation write durability on the other writes: `UpdateDocumentAsync`, `UpdateManyAsync`, `UpsertAsync`, `FindOneAndUpdateAsync` (with options) and `DeleteDocumentAsync` / `DeleteManyAsync` each gain an overload taking a `MongoDurabilityPolicy` before the token (for example `w: 1` plus `j: true` for a money write), applied on top of the collection's own policy; `MongoDurabilityPolicy.Default` leaves it unchanged. An implementer that queues writes overrides them and keeps the policy with the queued write.
- `GatewayOperationsTests` covers each operation against a real in-process MongoDB, through `MongoHelper` and through the default interface bodies.

## 5.1.0

Generic operations that callers kept reaching past the helper's surface for, additive. Every new `IMongoHelper` member has a default interface body, `MongoHelper` implements it through its durability policy and topology check, and `DelegatingMongoHelper` forwards it, so existing implementers and callers compile unchanged. An implementer that routes writes elsewhere (a queue, a journal) overrides the write members.

- Find-and-modify with the full driver options: `FindOneAndUpdateAsync(collection, filter, update, FindOneAndUpdateOptions<T, T>, token)` (sort to claim the oldest document, projection, `ReturnDocument`, upsert) and `FindOneAndDeleteAsync(collection, filter, FindOneAndDeleteOptions<T, T>, token)`.
- `CountUpToAsync` (count that stops at a limit), `AggregateAsync(..., AggregateOptions, token)` (for example `AllowDiskUse`), `GetProjectedPagedAsync` (skip window with a projection).
- `StreamAsync` and `StreamProjectedAsync`: a server cursor yielded as `IAsyncEnumerable<T>`, `batchSize` per round trip (`MongoStreaming` holds the shared cursor code).
- Typed index DDL: `EnsureIndexAsync<T>(collection, CreateIndexModel<T>, token)`, `EnsureIndexesAsync<T>` and `DropIndexAsync`. Sparse, partial filter and collation are the driver's own options. A same-named index with another spec throws `MongoCommandException` (it is not swallowed): the caller reconciles with `DropIndexAsync` and calls again.
- `CancellationToken` overloads on `GetSingleAsync`, `GetFilteredDocumentsAsync`, `GetProjectedAsync`, `CountAsync`, `ExistsAsync`, `AggregateAsync`, `CreateDocumentAsync` (a duplicate key surfaces as the driver's `MongoWriteException`), `UpdateDocumentAsync`, `UpdateManyAsync`, `UpsertAsync`, `ReplaceDocumentAsync`, `DeleteDocumentAsync` and `DeleteManyAsync`.
- `GenericGatewayOperationsTests` covers each operation against a real in-process MongoDB.

## 5.0.0 (breaking)

Reference-type members follow the Anointed hybrid casing rule (reference types PascalCase) and `LogMessage` is PascalCase too (AnointedAutomation.Logging 3.0.0, which this package now requires).

- `IMongoHelper.database` and `dbName` are now `Database` and `DbName`, on `IMongoHelper`, `MongoHelper` and `DelegatingMongoHelper`. Constructor and method parameters named `dbName` are unchanged. Implementers of `IMongoHelper` rename the two members.
- Every `LogMessage` member this package reads or writes uses the 3.0.0 names (`Message`, `LocalOperationName` and so on), and `LogMessageEventArgs.log` is `Log`. `MongoHelper.GetLogs()`, `LogAdded` and `ClearLogs` are otherwise unchanged.
- Stored names change with the members (owner decision 2026-11-30: Anointed hybrid casing on the wire and in storage too, no pins). `LogMessage` documents are written with `Message`, `MessageSource`, `LocalOperationName`, `ExceptionType`, `CallerMemberName`, `CallerFilePath`, `Category`, `StoreSlug`, `Properties` (and `StructuredProperties`, which the driver also maps) PascalCase, and `_id`, `messageType`, `timeStamp`, `callerLineNumber` as before. The driver defaults and `HybridElementNameConvention` give the same names. `BsonClassMapRegistrar.RegisterClassMaps()` does not register a `LogMessage` class map.
- Documents stored under the old lowercase names (`message`, `messageSource`, `localOperationName` and so on) no longer match the new names: migrate them, or read them with your own class map. Consumers that read raw log output must switch to the new field names.
- `LogMessageWireNamesTests` asserts the exact stored and serialized names for BSON (driver defaults and `HybridElementNameConvention`), System.Text.Json (plain, camelCase policy, hybrid) and Newtonsoft.Json (default and camelCase resolver), plus round trips.

## 4.0.0 (breaking)

Compiled with nullable reference types enabled (nullable was disabled before). The public API is now annotated, so consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors. Query behaviour is unchanged.

- `MongoHelper.database` throws `InvalidOperationException` when it is read before it was set (it returned null before), and assigning null throws `ArgumentNullException`. `dbName` is `string?` on `IMongoHelper`, `MongoHelper` and `DelegatingMongoHelper` (null until a factory or `MongoHelperConnector` sets it), and `MongoHelper.ReadOptions` is `MongoReadOptions?`.
- Lookups that return null when nothing matches are annotated: `IMongoHelper.GetByIdAsync`, every `GetSingleAsync` overload, `FindOneAndUpdateAsync` and `FindOneAndDeleteAsync` return `Task<T?>`, and `MongoRepository<TDoc>.GetByIdAsync` and `GetSingleAsync` return `Task<TDoc?>`. `TestConnection` returns `List<string>?` (null when the connection fails), and `MongoHelper.GetIdFromObj` and `GetIdFromObjAsString` return `object?` and `string?`.
- `sort` is `SortDefinition<T>?` (null keeps natural order) on `GetPagedAsync`, `GetFilteredDocumentsAsync`, `GetProjectedAsync`, the `GetPageAsync` overloads and `MongoPaging.GetPageAsync`. The `collation` of the collation overloads and the `projection` of `GetProjectedAsync` stay required.
- `RunInTransactionAsync` callbacks take `IClientSessionHandle?` (null when no transaction is used), and `BuildTransactionOptions` returns `TransactionOptions?` (null for driver defaults). The static `MongoHelper.LogAdded` and `LogCleared` events are nullable.
- `JObjectSerializer` and `LenientStringSerializer` derive from `SerializerBase<JObject?>` and `SerializerBase<string?>`, so `Deserialize` returns a nullable value (a BSON null).
- `BsonValueExtensions` accept a null document or value (as they always did) and say so: the receiver is `BsonDocument?` or `BsonValue?`, the lookup helpers (`GetValueOrNull`, `GetPath`, `PickFirstNonNull`, `GetFirstPresent`) return `BsonValue?`, and the `...OrNull` string helpers return `string?`. `GetStringOr` returns a non-null string whenever its `fallback` is non-null.
- `MongoIndexSpec.Name` and the `name` constructor argument are `string?`. `HybridCasing.Register` takes `IEnumerable<string>? denyList`, `Action? registerClassMaps` and `IEnumerable<Assembly>? toleranceAssemblies` (null means none), and `HybridCasing.BuildFilter` takes `IEnumerable<string>? denyList`. The timestamped repositories take `string? by` (null or blank records `SystemActor`) and `IReadOnlyList<string>? fields` (null records no fields).
- Arguments that were never valid now throw up front: `MongoHelper.MongoHelperConnector` throws `ArgumentNullException` for a null helper, and a document `_id` that has no string form makes the id page methods throw `InvalidOperationException` (it was a null in the list before).

## 3.4.0

Cancellation for the page-numbered reads, additive. New overloads instead of an optional parameter, so existing
callers and `IMongoHelper` implementers keep binary and source compatibility; the new members have default interface
bodies, and `MongoHelper` and `DelegatingMongoHelper` implement them explicitly.

- `GetPageAsync(collection, filter, sort, page, pageSize, cancellationToken)` and
  `GetDocumentIdPageAsync(collection, page, pageSize, cancellationToken)`, plus matching `MongoPaging` overloads. A
  cancelled token throws `OperationCanceledException` before any read; the token is passed to the Find,
  `CountDocumentsAsync` and `EstimatedDocumentCountAsync`. The tokenless overloads pass `CancellationToken.None`.
- Tests only, no behaviour change: boundary tests for the oversized-page guard that 3.3.0 already had (skip is
  computed in `long`; a skip past `int.MaxValue` throws `ArgumentOutOfRangeException`).

## 3.3.0

Page-numbered reads that return `AnointedAutomation.Objects.PaginatedResponse<T>`, additive. Default interface bodies
keep outside implementations compiling; `MongoHelper` and `DelegatingMongoHelper` have explicit versions.

- `GetPageAsync(collection, filter, sort, page, pageSize)`: 1-based page plus `totalItems`/`totalPages`; the page Find and
  a server-side `CountDocumentsAsync` of the same filter run concurrently.
- `GetDocumentIdPageAsync(collection, page, pageSize)`: ids only (projected to `_id`, ordered by `_id`); its total comes from `EstimatedDocumentCountAsync` (O(1) metadata count), so `totalItems` is an estimate. Named
  apart from the skip/limit `GetDocumentIdsPageAsync`, which has the same parameter types.
- `MongoPaging` (shared implementation, `MaxPageSize` = 1000). page < 1 or pageSize outside 1..1000 throws
  `ArgumentOutOfRangeException`. The skip/limit methods stay and are not obsolete.

## 3.2.0

Collation overloads, additive (#253). Each new `IMongoHelper` member has a default interface body that runs through
`database`, so implementations outside this package keep compiling; `MongoHelper` and `DelegatingMongoHelper` have
explicit versions.

- `GetSingleAsync(collection, filter, collation)`, `GetFilteredDocumentsAsync(collection, filter, sort, limit, collation)`
  (bounded: limit 1 or more), `CountAsync(collection, filter, collation)` and `ExistsAsync(collection, filter, collation)`.
  A null collation throws `ArgumentNullException`.
- `GetAllDocumentsAsync` and `MongoRepository<TDoc>.GetAllAsync` stay `[Obsolete]` (warning); the docs and message now
  say they load the whole collection into RAM and name `GetDocumentIdsPageAsync`, `GetPagedAsync` and the bounded
  `GetFilteredDocumentsAsync`. Nothing in this repository calls them.

## 3.1.0

Opt-in write durability, read preference and transactions. Additive only: `IMongoHelper` is unchanged, and a helper
built without options behaves exactly as in 3.0.0 (no `WithWriteConcern`, no `WithReadPreference`, no `hello`).

- `MongoDurabilityOptions` (immutable, validated): `WriteConcern` (`Default`, `W1`, `Majority`), `Journal` (`bool?`,
  null = server default), `Transactions` (`Off`, `Auto`, `Required`), and per-collection overrides through
  `ForCollections(names, policy)`. `MongoDurabilityPolicy.MoneyWrites` is majority + journaled.
- `MongoReadOptions(ReadPreference)`: a separate read option, not part of durability.
- `new MongoHelper(durability)`, `new MongoHelper(durability, readOptions)`, and the same overloads on
  `MongoHelperFactory`. `MongoHelper.GetCollection<T>(name)` is now public and returns the handle with the options applied.
- `MongoHelper.ValidateAsync()` runs `hello` once and throws `InvalidOperationException` when `Required` or any
  `Majority` policy meets a standalone server; it runs automatically on first use when the options need it. Settings are
  never silently downgraded. `DetectedTopology` and `EffectiveTransactionMode` expose the result.
- `MongoHelper.RunInTransactionAsync(callback)` honors the mode: Off and Auto-on-standalone run the callback with a null
  session; Required (or Auto on a replica set or sharded cluster) runs it in a session transaction. The
  transaction is started with the strictest configured policy (global or any `ForCollections` override): its write
  concern, read concern majority when that policy is majority, and read preference primary, because the driver ignores
  per-collection write concerns inside a transaction. No policy configured: driver default transaction options.
  `MongoHelper.BuildTransactionOptions()` returns those options for code that starts its own session.
- Write concern errors (`MongoWriteConcernException`) propagate to the caller unchanged.
