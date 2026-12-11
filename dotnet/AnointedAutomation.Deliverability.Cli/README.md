# AnointedAutomation.Deliverability.Cli
Jesus is King ✝️


`anointed-deliverability`, a dotnet tool for email deliverability preflight: SPF, DKIM and DMARC, `List-Unsubscribe`
and RFC 8058 one-click headers, Gmail and Yahoo bulk-sender readiness, and a 10DLC campaign registration check.

MIT licensed. Installs with:

```bash
dotnet tool install --global AnointedAutomation.Deliverability.Cli
anointed-deliverability --help
```

## Status

This release is the command shape from #836. `--help` prints the usage and exits `0`; no arguments or any other
argument prints the usage to standard error and exits `2`. The full command, the JSON report and `--fail-under` for CI
land with #844, on the same command name and package id.

Exit codes: `0` the audit passed (no error findings), `1` at least one error finding, `2` the arguments were invalid.
Only `--help` returns `0` in this release, because there is nothing to audit yet.
