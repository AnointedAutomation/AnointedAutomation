# Changelog: AnointedAutomation.Repository.MySql

## Unreleased

- Add `MySqlProviderCapabilities` and its `ProviderCapabilityMatrix` on `AnointedAutomation.Repository.Relational`, declaring each cross-provider conformance capability as supported or unsupported with a reason.

## 3.0.0 (breaking)

Requires AnointedAutomation.Logging 3.0.0, whose `LogMessage` members are PascalCase. This package exposes `LogMessage` and `LogMessageEventArgs` in its public API (`MySqlHelper.LogAdded` and `GetLogs()`), so handlers move to the new names: `e.log` is `e.Log`, and `.message`, `.messageSource`, `.localOperationName` and the other reference-type members are `Message`, `MessageSource`, `LocalOperationName` and so on. Query behaviour is unchanged.

## 2.0.0 (breaking)

Compiled with nullable reference types enabled (nullable was disabled before). The public API is now annotated, so consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors. Query behaviour is unchanged.

- `MySqlHelper.Database` throws `InvalidOperationException` when it is read before it was set (it returned null before), and assigning null throws `ArgumentNullException`. `DbName` and `ConnectionString` are `string?` on `IMySqlHelper` and `MySqlHelper` (null until set).
- Lookups that return null when nothing matches are annotated: `IMySqlHelper.GetByIdAsync` and `FirstOrDefaultAsync` return `Task<T?>`, and `IGenericRepository<T>.GetByIdAsync` and `FindSingleAsync` return `Task<T?>`. `GetTableNames` returns `List<string>?` (null when the query fails).
- A predicate that means "no filter" when null is annotated `Expression<Func<T, bool>>?` (`CountAsync`, `AnyAsync`, `GetPagedAsync`, `GetOrderedAsync` and `SelectAsync` on both the helper and the repository). `ExistsAsync`, `FindAsync` and `GetFilteredAsync` still require a predicate.
- The static `MySqlHelper.LogAdded` and `LogCleared` events are nullable.
- Arguments that were never valid now throw up front: `new MySqlHelper(connectionString)`, `MySqlHelperConnector` (null helper) and `new GenericRepository<T>(context)` throw `ArgumentNullException` instead of a `NullReferenceException` later.
