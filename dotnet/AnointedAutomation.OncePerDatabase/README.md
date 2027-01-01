# AnointedAutomation.OncePerDatabase

Jesus is King ✝️

Runs lazy database setup work once per (scope, database name) for the life of the process. Concurrent first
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

await OncePerDatabase.RunAsync("orders:indexes", databaseName, () => CreateIndexesAsync());

OncePerDatabase.Run("orders:indexes", databaseName, () => CreateIndexes());
```

- `IsDone(scope, databaseName)` is true after the work completes without an error.
- `Run` runs synchronous work and waits for the shared asynchronous run.
- `RunAsync` returns one shared task to callers that arrive while the work is in flight.
- A failed run is removed from the table, logged at Warning with the exception, and runs again on the next call.
- A blank scope or database name throws `ArgumentException`; a null work delegate throws `ArgumentNullException`.

The key is `scope + "|" + databaseName`, so keep tenant and database names distinct. The table keeps one entry per
key for the life of the process; it does not expire completed entries.
