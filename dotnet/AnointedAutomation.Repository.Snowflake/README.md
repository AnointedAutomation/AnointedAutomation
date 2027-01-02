# AnointedAutomation.Repository.Snowflake

ADO.NET-based Snowflake helper with a scoped session, explicit typed parameters, bounded/streaming/keyset queries, query ID and error accounting, capability checks, and guarded MERGE.

```csharp
using AnointedAutomation.Repository.Snowflake;

var session = new SnowflakeSession(connection, context, options);
await session.InitializeAsync();

var rows = await session.QueryAsync(
    "SELECT ID, NAME FROM MY_TABLE",
    Array.Empty<SnowflakeParameter>(),
    maxRows: 100,
    map: reader => reader.GetInt64(0));
```

The session requires an open, caller-owned connection. It never creates schema objects or retries uncertain writes. Merge requires a target whose metadata proves enforced unique constraints, and rejects duplicate source keys across batches or duplicate target keys before any DML.

Jesus is King ✝️