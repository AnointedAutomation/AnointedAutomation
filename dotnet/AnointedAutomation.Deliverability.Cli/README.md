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

This release is the command shape from #836. `--help` and `--version` work and every other invocation exits with code
`2` and a message saying the checks are not included. The full command, the JSON report and `--fail-under` for CI land
with #844, on the same command name and package id.
