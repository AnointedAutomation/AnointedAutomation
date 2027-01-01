# AnointedAutomation.OncePerDatabase

Jesus is King ✝️

Runs lazy database setup work once per (provider, scope, database name) for the life of the process. Concurrent first
callers share one run, and a failed run is removed and logged so the next call retries.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.OncePerDatabase.svg)](https://www.nuget.org/packages/AnointedAutomation.OncePerDatabase) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.OncePerDatabase.svg)](https://www.nuget.org/packages/AnointedAutomation.OncePerDatabase)

## Installation

```bash
dotnet add package AnointedAutomation.OncePerDatabase
```

- Target framework: `net10.0`
- Dependencies: AnointedAutomation.Logging

## Quick start

```csharp
using AnointedAutomation.Repository;

await OncePerDatabase.RunAsync("mongo", "orders:indexes", databaseName, () => CreateIndexesAsync());

OncePerDatabase.Run("mongo", "orders:indexes", databaseName, () => CreateIndexes());
```

- `IsDone(provider, scope, databaseName)` is true after the work completes without an error.
- `Run` runs synchronous work directly under the single-flight gate; it does not wait on an async task. It waits at most 30 seconds for another caller's in-flight run, throws `TimeoutException` (logged at Warning) when the timeout expires, and has an overload taking a `TimeSpan` timeout.
- `RunAsync` returns one shared task to callers that arrive while the work is in flight, and its `CancellationToken` cancels only that caller's wait, not the run.
- A failed run is removed from the table, logged at Warning with the exception, and runs again on the next call.
- A blank provider, scope or database name throws `ArgumentException`; a null work delegate throws `ArgumentNullException`.

The key is `provider + "|" + scope + "|" + databaseName`, so a Mongo database and a relational database with the same name do not collide. The table keeps one entry per key for the life of the process; it does not expire completed entries.
