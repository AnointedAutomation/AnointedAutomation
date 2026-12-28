# AnointedAutomation.ETL.Cli

Jesus is King ✝️

Local data migration runner (`anointed-etl`): discover, validate, preview, dry-run, apply, status, cancel, resume, verify, export, and a secure loopback host for graphical clients.

```bash
dotnet tool install --global AnointedAutomation.ETL.Cli
```

## Commands

- `discover --plan <path>`
- `validate --plan <path>`
- `preview --plan <path>`
- `dry-run --plan <path>`
- `apply --plan <path> --approve <digest>`
- `status --run-id <id>`
- `cancel --run-id <id>`
- `resume --run-id <id> --plan <path> --approve <digest>`
- `verify --plan <path>`
- `export --run-id <id> [--output <path>]`
- `serve --urls <url> [--allowed-origins <list>] [--allowed-hosts <list>] [--allowed-paths <list>] [--session-secret <secret>]`