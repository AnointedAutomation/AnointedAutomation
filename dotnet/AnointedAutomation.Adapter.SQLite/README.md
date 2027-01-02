# AnointedAutomation.Adapter.SQLite

Jesus is King ✝️

SQLite source and target adapter for AnointedAutomation.ETL. Covers local database files for simple data cleanup and migrations, including no-host deployment.

## Installation

```bash
dotnet add package AnointedAutomation.Adapter.SQLite
```

- Target framework: `net10.0`
- Dependencies: `AnointedAutomation.ETL`, `Microsoft.Data.Sqlite`

## What is inside

| Type | Purpose |
|---|---|
| `SQLiteSourceAdapter` | `ISourceAdapter`: read-only SQLite source (`Mode=ReadOnly`), schema from `PRAGMA table_info`, stable `rowid` ordering, schema/content fingerprint. |
| `SQLiteTargetAdapter` | `ITargetAdapter`: transaction-protected target, parameterized insert and upsert, readback by key, no DDL. |

## Safety and limits

- The source opens the database read-only; no write can be issued through it.
- No automatic DDL. The target table must already exist; the engine never creates or alters tables.
- All identifiers are validated against `^[A-Za-z_][A-Za-z0-9_]*$` and all values are bound as parameters; no dynamic SQL beyond bounded, validated identifiers.
- Explicit type affinities: TEXT→String, INTEGER→Integer, REAL/NUMERIC→Decimal (fixed scale 4), BLOB→Binary, BOOL→Boolean, dates→UTC ISO-8601. No silent coercion or fallback defaults; invalid values fail with a clear error.
- REAL/NUMERIC are binary floating point; the Decimal scale-4 mapping is best effort. Store exact decimals as TEXT.
- Upsert requires the key column to be unique (PRIMARY KEY or UNIQUE constraint).
- Fingerprint covers data source, table name, schema and file size.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
