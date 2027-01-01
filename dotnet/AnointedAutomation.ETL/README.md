# AnointedAutomation.ETL

Jesus is King ✝️

Provider-neutral ETL contracts and adapters for record migration between CSV/JSONL, MongoDB, and MySQL. Adapters implement a common source/target contract; the engine handles mapping, dry-run verification, deterministic resume by stable key, and per-row outcomes.

## Capabilities

| Adapter | Read | Write | Dry-run | Resume by key | Transactions | Upsert | Notes |
|---|---:|---:|---:|---:|---:|---:|---|
| CSV (`CsvRecordSource` / `CsvRecordTarget`) | Yes | Yes | Yes | Yes | No | No | RFC 4180 streaming parser/writer; preserves field text; atomic temp-file commit on write. |
| JSONL (`JsonlRecordSource` / `JsonlRecordTarget`) | Yes | Yes | Yes | Yes | No | No | One JSON object per line; typed envelopes preserve DateTimeOffset/Binary/ObjectId/Double; atomic temp-file commit. |
| MongoDB (`MongoRecordSource` / `MongoRecordTarget`) | Yes | Yes | Yes | Yes | No | Yes | Reads via `IMongoHelper.StreamAsync`; writes via `IMongoHelper.BulkWriteAsync` upserts with per-row outcomes. |
| MySQL (`MySqlRecordSource` / `MySqlRecordTarget`) | Yes | Yes | Yes | Yes | Yes | Yes | Existing table only; allowlisted quoted identifiers; bound parameters; keyset paging read; transactional batch upsert. |

## Connection setup

```csharp
using AnointedAutomation.ETL;
using AnointedAutomation.Repository.Mongo;
using AnointedAutomation.Repository.MySql;

// MongoDB (uses existing AnointedAutomation.Repository.Mongo helper)
MongoHelper mongo = new MongoHelper("myDatabase", "mongodb://localhost:27017");
IRecordSource mongoSource = new MongoRecordSource(mongo, "customers", filter: null, keyField: "id");
IRecordTarget mongoTarget = new MongoRecordTarget(mongo, "customers_import", keyField: "id");

// MySQL (uses existing AnointedAutomation.Repository.MySql helper; target table must already exist)
MySqlHelper mysql = new MySqlHelper("Server=127.0.0.1;Port=3306;Database=mydb;Uid=user;Pwd=secret;");
IRecordSource mysqlSource = new MySqlRecordSource(mysql, schema: null, table: "customers", columns: new[] { "id", "name", "amount" }, keyColumn: "id");
IRecordTarget mysqlTarget = new MySqlRecordTarget(mysql, schema: null, table: "customers", columns: new[] { "id", "name", "amount" }, keyColumn: "id");

// File adapters
using StreamReader csv = new StreamReader("input.csv");
IRecordSource csvSource = new CsvRecordSource(csv, new CsvOptions(), keyField: "id");
IRecordTarget jsonlTarget = new JsonlRecordTarget("out.jsonl", keyField: "id");

MigrationSummary summary = await MigrationEngine.RunAsync(
    csvSource,
    jsonlTarget,
    new MigrationOptions(batchSize: 500, dryRun: false, resumeAfterSourceKey: null),
    cancellationToken);
```

- Target framework: `net10.0`
- Dependencies: `AnointedAutomation.DataMapper`, `AnointedAutomation.DataMigration`, `AnointedAutomation.DataQuality`, `AnointedAutomation.Matching`, `AnointedAutomation.GraphTheory`, `AnointedAutomation.Logging`, `AnointedAutomation.RulesEngine`

## CSV / DataTable / IDataReader utilities

These utilities were moved from `AnointedAutomation.Optimization` into ETL. Existing `AnointedAutomation.Optimization` names remain as thin forwarding wrappers for compatibility.

```csharp
// CSV -> DataTable (explicit string schema; header names preserved)
DataTable table = DataTableConverter.ConvertCSVtoDataTable("input.csv", ',');

// IDataReader -> CSV (streamed; no full table materialized)
using IDataReader reader = command.ExecuteReader();
DataReaderConverter.CreateCsvFromDataReader(reader, "output.csv", ',');

// Streaming CSV read/write
using StreamReader sr = new StreamReader("input.csv");
foreach (CsvRecord record in CsvRecordReader.Read(sr, new CsvOptions { Delimiter = ',' }))
{
    // record.Cells in header order
}
CsvRecordWriter.PublishNewFile("output.csv", CsvRecordReader.Read(sr, new CsvOptions()));
```

- No DDL, no deletion, no arbitrary SQL from plans.
- MySQL identifiers are allowlisted and quoted; values are bound parameters.
- Credentials/DSNs/customer data are not logged.
- File targets are written atomically (temp file then move); dry-run leaves no output file.

## Limits

- MySQL target schema must already exist; the adapter validates identifiers/columns but does not create tables.
- Resume is deterministic by stable source key (`MigrationOptions.ResumeAfterSourceKey`); durable checkpoint storage is part of the broader ETL engine (#1912).
- MySQL integration tests require a disposable MySQL instance (`ETL_MYSQL_CONNECTION_STRING`); unit tests cover SQL shape, identifier validation, and typed mapping.

## Plan-based engine

Provider-neutral, resumable extract/transform/load engine. A caller supplies a declarative `MigrationPlan` and adapters; the engine performs discover, preview/validate, dry-run, operator-approved apply, and verify with machine-readable results.

- Target framework: `net10.0`
- Dependencies: `AnointedAutomation.DataMapper`, `AnointedAutomation.DataQuality`, `AnointedAutomation.Matching`, `AnointedAutomation.Logging`, `AnointedAutomation.Repository.Mongo`, `AnointedAutomation.Repository.MySql`

## What is inside

| Type | Purpose |
|---|---|
| `MigrationPlan` | Versioned serializable plan (mappings, target schema, key fields, mode, duplicate policy, batch size). `ComputePlanHash()` gives a stable hash for resume/revalidation. `ValidateSchemaCompatibility(sourceSchemaName, targetSchemaName)` checks the supplied schema names against the plan and that every mapping resolves to a declared target field. |
| `SchemaCompatibility` | Immutable result of `MigrationPlan.ValidateSchemaCompatibility`: whether the schemas are compatible, the issues found, and the validated source and target schema names. |
| `ISourceAdapter` / `ITargetAdapter` | Provider-neutral read/write contracts with schema discovery, capabilities, fingerprint, and readback. |
| `MigrationEngine` | Runs discover/validate/dry-run/apply/verify. Dry-run performs zero target writes. |
| `RunSummary` / `RowResult` | Machine-readable per-row outcomes: written, skipped, quarantined, ambiguous, failed, unresolved. |
| `MigrationCheckpoint` / `ICheckpointStore` | Resume state keyed by plan hash + source fingerprint. |
| `DataSchema` / `FieldSchema` | Explicit field types (string/integer/decimal(scale)/boolean/utc datetime/base64 binary/json). |
| `SchemaProfile` / `SchemaObjectProfile` | Reusable source/target profile: tables and collections, fields with provider type and provider-neutral type, keys, indexes, references, constraints, capabilities and opaque provider metadata. `Fingerprint()` gives a stable digest. |
| `ISchemaProfileProvider` / `SchemaProfiler` | Adapters that can report a full profile implement `ISchemaProfileProvider`; `SchemaProfiler.FromDataSchema` builds a profile from a flat `DataSchema` when a provider has no richer discovery. |
| `SchemaSampler` / `SchemaSample` / `FieldValueKindCounts` | Bounded read (1 to 1,000,000 records) that counts missing, null and empty values per field and counts the observed JSON value kinds (string, number, true/false, array, object). `FieldSample.TypeMismatch` is true when an observed kind does not fit the declared `FieldType` or list shape, such as numbers in a declared string field. No value is recorded; the caller supplies the timeout through the cancellation token. |
| `MigrationPlanValidator` / `MigrationPlanValidation` | Versioned validation of a plan against both profiles: key crosswalk, types, decimal precision/scale, datetime time zones, nullability, array shape, dropped and renamed fields, references, capabilities, deterministic parent-first order and reference cycles. It performs no writes and creates no DDL. |
| `MigrationPlanApproval` | Pins the plan hash and both schema fingerprints. `IsCurrentFor` returns false after the plan, the source or the target schema changes. |
| `ConnectionProfile` / `TrustPolicy` | Typed endpoint metadata (provider, host, port, database, TLS trust policy) with validated host, provider and database names. Carries no secrets. |
| `CredentialRef` | Opaque credential reference (provider id + key). No get-secret API, no implicit string cast, masked `ToString()`. Safe to store in plan metadata. |
| `ICredentialProvider` | Resolves a secret at execution time. Built-ins: `InMemoryCredentialProvider`, `CachingCredentialProvider`, `NoCredentialProvider`; OS keychain/vault via `IKeychainCredentialProvider` / `KeychainCredentialProvider`. |
| `ConnectionIdentityProbe` / `ICredentialIdentityInspector` | Probes the read and write identities separately and rejects a privilege mismatch or a shared identity. |
| `ConnectionStringRedactor` | Masks passwords in connection strings/DSNs and secret values in error text. |
| `TransformationRecipe` / `TransformationStep` | Versioned declarative recipe for typed business transformations: select, rename, drop, filter, cast, default, normalize, split, concatenate, union, lookup, distinct, group/aggregate, pivot, unpivot and stable sort. `ToJson`/`FromJson` round-trip and `ComputeHash` gives a stable digest. GroupAggregate uses `TransformationAggregateKind` (count, sum, min, max, average). |
| `TransformationEngine` / `TransformationOptions` | Runs a recipe with bounded memory and expansion limits. Working stores spill to a protected local directory when they exceed `MaxInMemoryRows`; the directory is removed after success, cancellation or failure. `RunAsync` returns the full result; `PreviewAsync` returns the first declared rows plus full counts and lineage. |
| `TransformationTable` / `TransformationResult` / `TransformationPreview` | Named input tables for Union and Lookup; deterministic output rows, exact per-step counts (`TransformationStepCount`), final field lineage (`FieldLineageEntry`) and lookup issues (`LookupIssue`, key hash only). |

## Example

```csharp
MigrationPlan plan = new MigrationPlan(
    planVersion: "1.0",
    name: "contacts-csv-to-db",
    sourceSchemaName: "csv",
    targetSchemaName: "contacts",
    sourceKeyField: "id",
    targetKeyField: "id",
    applyMode: ApplyMode.Upsert,
    duplicatePolicy: DuplicatePolicy.Quarantine,
    batchSize: 500,
    mappings: new[] { FieldMapping.Create("id", "id").Required(), FieldMapping.Create("name", "name") },
    targetSchema: new[] { new FieldSchema("id", FieldType.String, required: true, scale: null), new FieldSchema("name", FieldType.String, required: false, scale: null) });

MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());
RunSummary dryRun = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: true, allowResume: false, expectedSourceFingerprint: null), ct);
RunSummary applied = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: true, expectedSourceFingerprint: dryRun.SourceFingerprint), ct);
VerificationReport verify = await engine.VerifyAsync(plan, applied.Rows, target, ct);
```

## Schema profiler and plan validator

```csharp
SchemaProfile source = SchemaProfiler.FromDataSchema(sourceSchema, SchemaObjectKind.Table, "id", sourceAdapter.Capabilities);
SchemaProfile target = SchemaProfiler.FromDataSchema(targetSchema, SchemaObjectKind.Table, "id", targetAdapter.Capabilities);
MigrationValidationOptions options = new MigrationValidationOptions(DroppedFieldPolicy.Error, ReferenceCyclePolicy.Reject, KeyMappingPolicy.CopySourceKey);
MigrationPlanValidation validation = MigrationPlanValidator.Validate(plan, source, target, options);
if (!validation.IsValid) { /* read validation.Findings; nothing was written */ }
MigrationPlanApproval approval = validation.CreateApproval(plan);
SchemaSample sample = await SchemaSampler.SampleAsync(sourceAdapter, source, "orders", 1000, cancellationToken);
```

- A provider profile keeps its own type names and metadata; the validator compares the provider-neutral `FieldType` and never requires two providers to use the same native type.
- `MigrationPlanValidator.SupportedPlanVersion` is `1.0`; any other plan version is a blocking finding.
- Dropped target fields are errors unless `DroppedFieldPolicy.Allow` acknowledges them; they are then warnings. A rename is any mapping whose source and target paths differ and is reported in `RenamedFields`.
- A type change needs an explicit DataMapper converter. Decimal scale or integer digits (precision minus scale) that do not fit the target, a target length bound that may cut a value, an array/scalar change and null into a required target field are findings, never silent loss.
- A datetime mapping compares the declared `FieldProfile.TimeZone` of both sides. A different zone, or a zone declared on one side only, is an error without an explicit converter and a warning with one, so a value never shifts silently.
- Sampling counts the JSON value kinds per field and reports `TypeMismatch` when the declared type or list shape does not fit what the source holds. Counts only: no value is read into the result.
- Reference cycles are rejected by default. `ReferenceCyclePolicy.StageDeferred` accepts a cycle only as a warning with `RequiresStaging = true`; the validator never creates staging DDL. `Cycles` reports the first cycle found, not every cycle.
- Field names follow the case rule of the object that declares them: a case-insensitive target counts `Email` and `email` as one field. The key crosswalk and the sampler follow the same rule.
- An integer into a decimal needs 19 integer digits (precision minus scale) to hold every 64-bit value; fewer is a `DecimalPrecisionLoss` warning, and a target with no declared precision is a `DecimalPrecisionUnknown` warning, never treated as safe.
- Order comes from `AnointedAutomation.GraphTheory` over the target references, so parents are listed before children and the order is deterministic.
- Check constraints, a provider without readback and explicit converters are reported in `UnsupportedDimensions`; they are surfaced, never ignored.
- An approval is valid only while the plan hash and both profile fingerprints match the approved digests. A changed target schema invalidates it.

## Behavior notes

- CSV reading is strict: empty or duplicate headers and rows whose cell count differs from the header throw `CsvException`. Cell values are preserved exactly (no trimming, no header rewriting). Quoted fields, CR/LF/CRLF, BOM, Unicode and leading zeros round-trip.
- Type conversion in `DataTableConverter` / `DataReaderConverter` mapping logs conversion failures and sets the property to null/default, matching the legacy Optimization behavior.
- `ChunkDataReader` and `JsonFlattener` remain available under `AnointedAutomation.Optimization` as forwarding wrappers for compatibility.

## Typed business transformations and lookup joins

`TransformationEngine` executes a versioned declarative recipe over the primary rows and named tables. Per-row select/rename/drop/cast/default/split/concatenate steps reuse `AnointedAutomation.DataMapper` mapping and converters; normalize uses `AnointedAutomation.DataQuality` normalizers; filter conditions compile to `AnointedAutomation.RulesEngine` three-valued typed expressions; group/aggregate follows the Reporting count, sum, min, max and average decimal semantics (first-appearance group order, missing distinct from null) with an internal accumulator, so `ETL` does not reference `Reporting` (Reporting depends on ETL for its shared CSV primitive). No parallel SQL engine, scripting runtime or reporting clone is introduced.

```csharp
TransformationRecipe recipe = new TransformationRecipe
{
    PlanVersion = TransformationRecipe.SupportedRecipeVersion,
    Name = "orders-shaping",
    SourceSchema = new DataSchema("orders", new[]
    {
        new FieldSchema("order_id", FieldType.String, required: true, scale: null),
        new FieldSchema("sku", FieldType.String, required: true, scale: null),
        new FieldSchema("unit_price", FieldType.String, required: true, scale: null)
    }),
    Steps = new List<TransformationStep>
    {
        new TransformationStep { Name = "cast price", Kind = TransformationStepKind.Cast, SourceField = "unit_price", TargetType = FieldType.Decimal, TargetScale = 2 },
        new TransformationStep
        {
            Name = "suppliers",
            Kind = TransformationStepKind.Lookup,
            TableName = "suppliers",
            LeftKeyFields = new List<string> { "sku" },
            RightKeyFields = new List<string> { "sku" },
            JoinKind = LookupJoinKind.Left,
            Cardinality = LookupCardinality.OneToOne,
            RightPrefix = "sup_",
            RightFields = new List<string> { "supplier", "list_price" }
        }
    }
};
string json = recipe.ToJson();
TransformationRecipe restored = TransformationRecipe.FromJson(json);
TransformationResult result = await TransformationEngine.RunAsync(restored, orders, tables, new TransformationOptions { MaxInMemoryRows = 10000 }, cancellationToken);
```

- Explicit lookup cardinality (`OneToOne`, `OneToMany`, `ManyToMany`) and join kind (`Inner`, `Left`, `Full`). One-to-one duplicate right keys are reported as ambiguous (`LookupIssue` with reason `ambiguous-right-key`); missing keys are reported as `missing-key`. Issues carry a SHA-256 key hash only, never raw business keys. Left rows are not silently dropped or multiplied: ambiguous/unmatched left rows are kept once for left/full joins, counted in `UnmatchedLeftRows` / `AmbiguousLookups`, and right-only rows are counted in `UnmatchedRightRows` / `RightOnlyRows`.
- `MaxExpansionPerKey` and `MaxExpansionRows` stop one-to-many or many-to-many expansion with `TransformationLimitExceededException` before unbounded output is produced.
- Missing, null and empty are preserved: missing fields stay absent, explicit nulls stay null unless a Default step applies, and empty strings stay empty. Decimal scale and UTC instants are preserved; lossy casts and missing offsets fail with `TransformationException`.
- Filters use the three-valued result of RulesEngine conditions; `IndeterminatePolicy` is `Exclude`, `Include` or `Error`, with indeterminate rows counted. Condition, cast, split, concatenate and lookup type mismatches fail with clear messages that name the step, row index and field, without raw business values.
- Joins and sort are bounded by partitioning into spill files and external merge sort under `SpillDirectory` (system temp by default, owner-only permissions on non-Windows). Each run cleans its spill directory on success, cancellation and failure. Output order is deterministic and stable.
- `TransformationResult.StepCounts` reconciles filtered, distinct, joined, expanded and aggregated counts per step; `Lineage` names source fields and the producing step for every final field.

## Read-only data health report

`DataHealthReportEngine` runs a versioned `DataHealthRecipe` against any `ISourceAdapter` and its related
read-only sources. The recipe has no target and declares no writes; a source that reports write capability is
still only read. The report combines schema profiling (`SchemaSampler`), completeness and format checks
(`AnointedAutomation.DataQuality`), exact duplicate groups and probable duplicate scoring without merging
(`AnointedAutomation.Matching`), orphaned references, and date/amount outliers. Probable duplicate comparison is blocked by the first match field's normalized value; rows with a blank value for that field have no block key and are not compared, so pairs that do not share a block key are not compared. Blocks over MaxCandidatesPerBlock or MaxComparisonsPerBlock are routed to review rather than compared all-pairs. Each finding carries an exact
count and a bounded sample that is masked by default; `DataHealthSummary` is the machine-readable starting plan
for another recipe. Repeat runs produce identical output.

```csharp
DataHealthRecipe recipe = new DataHealthRecipe
{
    PlanVersion = DataHealthRecipe.SupportedDataHealthPlanVersion,
    Name = "donor-health",
    ObjectName = "donors",
    KeyFields = new List<string> { "id" },
    RequiredFields = new List<string> { "name" },
    FormatChecks = new List<DataHealthFormatRule> { new DataHealthFormatRule { Field = "email", RuleId = "email-format", Pattern = "^[^@]+@[^@]+$" } },
    References = new List<DataHealthReferenceRule> { new DataHealthReferenceRule { FromField = "parent_id", ToObject = "parents", ToField = "id" } },
    AmountRanges = new List<DataHealthAmountRangeRule> { new DataHealthAmountRangeRule { Field = "amount", Min = 0m, Max = 1000000m } }
};
DataHealthReport report = await DataHealthReportEngine.RunAsync(source, recipe, new DataHealthOptions(), cancellationToken);
string json = report.ToJson();
string startingPlan = report.Summary.ToJson();
```

## Safety and limits

- No automatic DDL, CDC, or destructive sync. No delete by default. `ApplyMode` is Insert or Upsert only.
- Null and missing are distinct: missing required mapping yields `missing`; JSON null yields `null-required`/type failure as declared.
- Decimal values must be JSON decimals with declared scale (no binary floating-point coercion). DateTime must be UTC (`Z`/+00:00).
- Dry-run writes nothing. Apply checkpoints committed batches and records per-row outcomes including `Unresolved`.
- Unknown target write outcome stops the run; resume/readback reconciles before retry. Repeated apply is idempotent by target key.
- Altered plan or source fingerprint requires revalidation (`ExpectedSourceFingerprint` / plan hash mismatch).
- Duplicate keys: Error/Quarantine/KeepFirst (explicit). Fuzzy ambiguity is reported, never auto-merged; comparison is blocked (not O(n²) full scan).
- Verification reports counts/readback presence; a count match alone does not prove correctness. No universal atomic rollback; compensation is provider-specific and out of scope.
- No secrets/PII are recorded in row messages/evidence by the engine; adapters must also avoid logging raw credentials. Credential references are opaque and secrets are resolved only by an `ICredentialProvider` at execution time.

## Compatibility matrix (core)

| Area | Supported |
|---|---|
| Sources/targets | Any `ISourceAdapter` / `ITargetAdapter` (in-memory fixtures in tests; file/DB/SaaS adapters are separate packages). |
| Modes | Insert, Upsert (idempotent by key). |
| Schema | Explicit pre-existing target schema. No DDL. Profiles keep native types, keys, unique indexes, references, constraints and provider metadata. |
| Schema validation | Versioned plan validation against both profiles, with a deterministic parent-first order; a reference cycle needs `ReferenceCyclePolicy.StageDeferred`; schemas with constraints that cannot be checked are listed in `UnsupportedDimensions`. |
| Approval | Pinned to the plan hash and both schema fingerprints; a changed target schema invalidates it. |
| Types | string, integer, decimal(scale), boolean, datetime-utc, binary(base64), json. |
| Resume | Checkpoint by plan hash + source fingerprint; stable source id ordering. A Failed row is retried on resume; an Unresolved row stays blocked until readback proves the outcome, and the reconciled result is saved. |
| Relationships | A foreign-key path maps like any other field (for example `owner.id` to `parentId`). Rows apply in stable source order, so a child whose parent is unresolved is blocked and never written without proof. |
| Progress | Optional `IProgress<MigrationProgress>` reports each processed row and the source total. |
| Changed source | The engine indexes the source first, then streams it. A record that appears, disappears or changes order between the passes fails the run. |
| Concurrency | Caller controls execution; engine processes bounded batches sequentially. |

## Secure local connection profiles and credentials

A `ConnectionProfile` is metadata only. It holds the provider, host, port, database, the TLS
`TrustPolicy` and two opaque `CredentialRef` values (one for read, one for write). Host, provider
and database names are validated on construction: a scheme, path, query, whitespace or control
character is rejected (`ArgumentException` names the parameter).

A `CredentialRef` holds a provider id and a key, never the secret. It has no get-secret API and no
implicit string conversions, and `ToString()` returns `*****`. Secrets stay inside an
`ICredentialProvider` and are resolved only at execution time, so a serialized migration plan
never contains a secret. `ConnectionStringRedactor.Redact` masks passwords in DSNs and
`ConnectionStringRedactor.RedactSecret` masks secret values in exception text; probe exceptions
are redacted before they are thrown.

### Credential providers

- `InMemoryCredentialProvider` keeps secrets in memory only and is `IDisposable`; dispose clears
them. Secrets are keyed by the explicit credential key from the reference (never a hash), the key
and value are validated (null or empty throws), and the provider rejects references that name a
different `ProviderId`, so source and destination providers stay isolated. It supports `AddSecret`,
`RotateSecret`, `RevokeSecret`, `DeleteSecret` and `ClearSecrets`.
- `CachingCredentialProvider` wraps another provider and caches resolved secrets for a bounded
duration. After the duration expires (or after `Invalidate`/`InvalidateAll`), the next read sees a
rotated or revoked secret, which covers a caller that is paused while the secret rotates. Every
async method honors the cancellation token.
- `NoCredentialProvider` always fails secure; it never returns a secret.
- `IKeychainCredentialProvider` / `KeychainCredentialProvider` is the OS keychain or customer
vault contract. `KeychainCredentialProvider` checks `IsAvailableAsync` before every read and throws
`KeychainUnavailableException` when the keychain is locked, missing or unavailable, without any
plaintext fallback.

`ConnectionProfile.BuildDsn` takes the role (read or write), the database username from the
resolved credential and the resolved secret. Values are quoted and escaped, so a secret with `;`,
`=` or quotes cannot add or override DSN keys. `ConnectionStringRedactor.Redact` masks URI
passwords up to the last `@` before the path, and key-value secrets containing `;` (quoted or
bare) are masked up to the next known connection string key.

Platform notes for keychain implementations:

- **Windows:** back `KeychainCredentialProvider` with Windows Credential Manager or DPAPI. Report
  `Platform = "windows"`. If the vault is unavailable or locked, return `false` from
  `IsAvailableAsync`; do not read a plaintext file.
- **macOS:** back it with the macOS Keychain (`SecItemCopyMatching`). Report
  `Platform = "macos"`. A denied or locked keychain must fail the availability check and resolve
  with `KeychainUnavailableException`.
- **Linux:** back it with the Secret Service (libsecret) or a configured vault. Report
  `Platform = "linux"`. When no Secret Service session exists (headless or locked), return `false`
  from `IsAvailableAsync` and fail secure; do not read environment variables or files as a fallback.

### TLS and certificate validation

`TrustPolicy.RequireSsl` is the single source of truth for TLS on a profile. `AllowInvalidCertificate`
requires TLS to be enabled. `TrustPolicy.ValidateCertificate` rejects an expired or not-yet-valid
certificate, a subject that does not match the host (or one of `AllowedSubjectNames`), and a
certificate that does not chain to a trusted root (a self-signed certificate is rejected) with
`TlsCertificateValidationException` unless `AllowInvalidCertificate` is true. Expiry uses an
injectable `TimeProvider` (default `TimeProvider.System`); an optional `X509ChainPolicy` covers a
private trust store. `AllowedSubjectNames` is copied into a read-only list on construction and
rejects a null array.

### Identity probe

Use `ConnectionIdentityProbe` with separate read and write providers and an
`ICredentialIdentityInspector`: it resolves the read secret from the read provider, inspects the
read identity, then resolves the write secret from the write provider and inspects the write
identity. It throws `CredentialProbeException` when the read identity cannot read, the read
identity can write (privilege mismatch), the write identity cannot write, or both credentials
resolve to the same identity. All probe exceptions honor cancellation and redact secrets. Every
catch logs the redacted message with the provider id and credential key at Warning before it
rethrows.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
