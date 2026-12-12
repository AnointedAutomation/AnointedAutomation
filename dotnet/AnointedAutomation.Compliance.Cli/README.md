# AnointedAutomation.Compliance.Cli

Jesus is King ✝️

The `anointed-compliance` command runs the AnointedAutomation.Compliance readiness auditors (SOC 2, ISO 27001, HIPAA and GDPR) over a local checkout. It writes the run as JSON and as a SARIF log and can fail the build on a new failing control. It is a readiness audit, not a certification: every check is static and local, and no data leaves the machine.

## Status

- Not published to NuGet yet. The project sets `IsPackable=false` and its version is `1.0.0`; every run records that version.
- Target framework: `net10.0`
- Dependencies: `AnointedAutomation.Compliance` and `AnointedAutomation.Logging` (project references).

## Run

From the repository root:

```bash
dotnet run --project dotnet/AnointedAutomation.Compliance.Cli --configuration Release -- run --framework soc2 --path .
```

The tool writes a summary to standard output and the failing controls with their first finding and a fix line. To keep the reports, add `--json` and `--sarif`. To see the usage text:

```bash
dotnet run --project dotnet/AnointedAutomation.Compliance.Cli --configuration Release -- --help
```

## Options

| Option | Meaning | Default |
|---|---|---|
| `run` | The only command. Any other first argument is a usage error. | required |
| `--framework <soc2\|iso27001\|hipaa\|gdpr>` | The framework to audit. `soc-2` and `iso-27001` are accepted too. | required |
| `--path <directory>` | The checkout to audit. The directory must exist. | `.` |
| `--json <file>` | Write the run as JSON. The directory is created when missing. | none |
| `--sarif <file>` | Write the run as a SARIF 2.1.0 log. The directory is created when missing. | none |
| `--soa <file>` | Write the ISO/IEC 27001 Statement of Applicability draft. Needs `--framework iso27001`. | none |
| `--baseline <file>` | The baseline to compare against. A file that does not exist is a usage error. | none |
| `--update-baseline` | Rewrite the baseline with this run. Needs `--baseline`. | off |
| `--fail-on <new\|any\|none>` | When the exit code is 1. | `new` |
| `--help`, `-h`, `help` | Print the usage text and exit 0. Must be the only argument. | none |

An option can be given once. `--update-baseline` and `--help` take no value.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | The failure rule was met, or `--fail-on none`, or `--help`. |
| 1 | The failure rule was not met: with `--fail-on new`, a failing control that is not in the baseline; with `--fail-on any`, any failing control. |
| 2 | A usage error: an unknown option or value, a missing `--framework`, a path that does not exist, a baseline that cannot be read, an audit that did not complete, or a report that could not be written. |

`--fail-on none` writes the reports and always exits 0.

## Baselines

A baseline records the controls that already failed when it was taken, one file per framework under `.github/compliance-baselines` (`soc2.json`, `iso27001.json`, `hipaa.json`, `gdpr.json`). With `--baseline` and `--fail-on new`, only failures that are not in that file count, so debt that predates the change does not block it.

```bash
dotnet run --project dotnet/AnointedAutomation.Compliance.Cli --configuration Release -- run --framework soc2 --path . --baseline .github/compliance-baselines/soc2.json --fail-on new
```

To take a new baseline after the debt is accepted:

```bash
dotnet run --project dotnet/AnointedAutomation.Compliance.Cli --configuration Release -- run --framework soc2 --path . --baseline .github/compliance-baselines/soc2.json --update-baseline
```

A missing baseline file is an exit code 2, never an empty backlog, so a wrong path cannot silently turn every failure into a new one.

## CI

The pull request gate is [.github/workflows/compliance-audit.yml](../../.github/workflows/compliance-audit.yml). It runs every framework with `--json`, `--sarif`, `--baseline` and `--fail-on new`, reads the baseline from the base branch so a pull request cannot add its own failures, and uploads the SARIF log to code scanning.

## Tests

`dotnet test dotnet/AnointedAutomation.Compliance.Tests` covers the argument parser and the exit codes.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.
