# AnointedAutomation.Repository.PostgreSql

Jesus is King ✝️

A native PostgreSQL helper and generic repository over Npgsql. `PostgreSqlHelper` owns a thread-safe `NpgsqlDataSource` pool, opens a pooled connection per operation, runs parameterized queries, streams rows with bounded command timeouts, and supports transactions with savepoints. `GenericRepository<T>` maps entities by convention and provides async CRUD, keyset paging and optional concurrency checks.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Repository.PostgreSql.svg)](https://www.nuget.org/packages/AnointedAutomation.Repository.PostgreSql) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Repository.PostgreSql.svg)](https://www.nuget.org/packages/AnointedAutomation.Repository.PostgreSql)

## Installation

```bash
dotnet add package AnointedAutomation.Repository.PostgreSql
```

- Target framework: `net10.0`
- Dependencies:
  - [AnointedAutomation.Logging](https://www.nuget.org/packages/AnointedAutomation.Logging)
  - [Npgsql](https://www.nuget.org/packages/Npgsql) 8.0.4

## Quick start

```csharp
using System.Collections.Generic;
using System.Threading.Tasks;
using AnointedAutomation.Repository.PostgreSql;
using NpgsqlTypes;

public class Customer
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public static class Example
{
    public static async Task RunAsync(string connectionString)
    {
        await using PostgreSqlHelper helper = new PostgreSqlHelper(connectionString);
        IGenericRepository<Customer> customers = new GenericRepository<Customer>(helper, "customers");

        Customer added = await customers.AddAsync(new Customer { Email = "john@example.com", IsActive = true });
        Customer? byId = await customers.GetByIdAsync(added.Id);
        List<Customer> page = await customers.GetPagedAsync(20);
        long count = await customers.CountAsync("\"IsActive\" = @p0", new[] { new PgParameter("p0", NpgsqlDbType.Boolean, true) });
        await customers.DeleteAsync(added.Id);
    }
}
```

## API overview

All types are in the `AnointedAutomation.Repository.PostgreSql` namespace.

Column names are quoted property names (for example `"IsActive"`), not snake_case. `AddRangeAsync` runs in a transaction. `UpdateAsync`/`DeleteAsync` throw when `useConcurrency` is true but no usable `Version` is provided.

### `IPostgreSqlHelper` / `PostgreSqlHelper`

| Member | Description |
|---|---|
| `NpgsqlDataSource DataSource` | The shared, thread-safe pool. |
| `string ConnectionString` | The connection string the helper was built from. |
| `string? Schema` | Optional default schema for unqualified identifiers. |
| `TestConnectionAsync` | Opens a connection and runs `SELECT 1`. |
| `ExecuteNonQueryAsync` | Runs a parameterized non-query on its own pooled connection. |
| `ExecuteScalarAsync<T>` | Runs a parameterized scalar query on its own pooled connection. |
| `QueryAsync<T>` | Streams rows from a parameterized query on its own pooled connection. |
| `QueryFirstOrDefaultAsync<T>` | Returns the first row of a parameterized query, or default. |
| `BeginTransactionAsync` | Begins a transaction with an isolation level and returns `IPostgreSqlTransaction`. |
| `QuoteIdentifier` | Quotes one identifier segment safely. |
| `static GetLogs()`, `static ClearLogs()`, events `LogAdded`, `LogCleared` | Static `LogMessage` buffer. |

### `IPostgreSqlTransaction`

`Connection`, `CommitAsync`, `ExecuteNonQueryAsync`, `ExecuteScalarAsync<T>`, `QueryAsync<T>`, `QueryFirstOrDefaultAsync<T>`, `RollbackAsync`, `RollbackToSavepointAsync`, `SavepointAsync`.

### `IGenericRepository<T>` / `GenericRepository<T>`

Constructor: `GenericRepository<T>(IPostgreSqlHelper helper, string tableName, string? schema = null, string keyPropertyName = "Id")`.

| Area | Methods |
|---|---|
| Read | `ExistsAsync`, `CountAsync`, `GetByIdAsync`, `GetPagedAsync` |
| Write | `AddAsync`, `AddRangeAsync`, `TryInsertAsync`, `UpdateAsync`, `DeleteAsync` |

### Other types

| Type | Description |
|---|---|
| `PgParameter` | A typed parameter bound to a native PostgreSQL command. |

## Related packages

- [AnointedAutomation.Logging](https://www.nuget.org/packages/AnointedAutomation.Logging): the `LogMessage` type used for the log buffer.
- [AnointedAutomation.Repository.MySql](https://www.nuget.org/packages/AnointedAutomation.Repository.MySql): the MySQL counterpart.
- [AnointedAutomation.Repository.Relational](https://www.nuget.org/packages/AnointedAutomation.Repository.Relational): provider-neutral ADO.NET input binding and streaming.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue at [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues).
