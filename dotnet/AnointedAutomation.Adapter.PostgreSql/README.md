# AnointedAutomation.Adapter.PostgreSql

Jesus is King ✝️

PostgreSQL source and target adapter for AnointedAutomation.ETL. Covers read-only schema discovery, keyset scans, explicit type and precision mapping, parameterized writes and transaction-protected upsert.

## Installation

```bash
dotnet add package AnointedAutomation.Adapter.PostgreSql
```

- Target framework: `net10.0`
- Dependencies: `AnointedAutomation.ETL`, `Npgsql`

## What is inside

| Type | Purpose |
|---|---|
| `PostgreSqlSourceAdapter` | `ISourceAdapter`: read-only PostgreSQL source, schema from `information_schema`, stable keyset ordering, schema/content fingerprint. |
| `PostgreSqlTargetAdapter` | `ITargetAdapter`: parameterized insert/upsert with `ON CONFLICT`, readback by key, transaction-protected writes. |
| `PostgreSqlTypeMap` | Explicit PostgreSQL type mapping and conversion rules for the ETL adapter contract. |

Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️