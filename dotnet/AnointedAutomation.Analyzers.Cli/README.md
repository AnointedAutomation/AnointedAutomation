# AnointedAutomation.Analyzers.Cli

Jesus is King ✝️

The `anointed-analyze` dotnet tool runs the [AnointedAutomation.Analyzers](https://www.nuget.org/packages/AnointedAutomation.Analyzers) rules (AA0001 to AA0007) over any solution or project, filters the findings, writes JSON, SARIF 2.1.0 and baseline files, and returns an exit code for a script or CI job.

## Installation

```bash
dotnet tool install -g AnointedAutomation.Analyzers.Cli
anointed-analyze path/to/MySolution.sln
```

## Usage

```text
anointed-analyze <solution.sln|solution.slnx|project.csproj> [options]
```

| Option | Meaning |
|---|---|
| `--rules <AA0001,AA0007>` | The rules to run. The default is all of AA0001 to AA0007. |
| `--severity <warning\|error>` | Report findings at this severity or higher. The default is `warning`. |
| `--baseline <file>` | Report and fail only on findings that are not in this baseline. |
| `--write-baseline <file>` | Write the current findings as a baseline and exit 0. |
| `--json <file>` | Write the findings as a JSON array. |
| `--sarif <file>` | Write the findings as a SARIF 2.1.0 log. |
| `--exclude <glob>` | Skip findings whose path relative to the solution or project matches the glob. Repeatable. |
| `--help`, `-h` | Print the usage text and exit 0. |

The path is required and has no default. The tool runs the selected rules over every C# project in the solution or project.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | No findings, or no new findings when a baseline gates the run. |
| 1 | Findings that are not in the baseline. |
| 2 | A usage error or a report that could not be written. |
| 3 | The solution or project could not be loaded, or no C# project produced a compilation. |

## Reports and baselines

`--json` writes an array of findings with the keys `ruleId`, `severity`, `path`, `line`, `column` and `message`. `--sarif` writes a SARIF 2.1.0 log with one result per finding and one rule object per rule id.

`--write-baseline` writes the current findings as a file with `toolVersion`, `generatedAt` and `findings`, each entry holding `ruleId`, `path` and `message`. The line and column are not part of the baseline key, so moving a finding does not make it new. `--baseline` reads the same file and gates the run on findings that are not in it.

A glob uses `*` for any characters within a path segment, `?` for one character, and `**` for any characters across segments. A glob without a slash matches the file name.

## License

MIT. Copyright © Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE).
Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.Analyzers.Cli
