# AnointedAutomation.AdGrantsCompliance.Cli

Jesus is King ✝️

The `adgrants-lint` dotnet tool. It reads a folder of Google Ads CSV exports, runs the Google Ad Grants policy rules
offline and writes a text, Markdown, JSON or SARIF report with CI exit codes. No API, no OAuth, no network, no changes
to the account.

```
dotnet tool install --global AnointedAutomation.AdGrantsCompliance.Cli
adgrants-lint <folder> [--format text|markdown|json|sarif] [--fail-on error|warning]
```

| Option | What it does |
|---|---|
| `<folder>` | The folder with the exports. Required. |
| `--format <name>` | `text` (default), `markdown`, `json` or `sarif`. |
| `--fail-on <level>` | `error` (default) or `warning`: the gate fails on that severity or above. |
| `--baseline <file>` | Suppress the findings the baseline lists, and say how many it suppressed. |
| `--write-baseline <file>` | Write the error and warning fingerprints of this run, then exit 0. |
| `--options <file.json>` | Read `ComplianceOptions` from a JSON file. |
| `--map <Type>=<file>` | Read a report from another file name. Repeat for each report. |
| `-h`, `--help` | Show the usage text. |

Exit codes: 0 the gate passed, 1 findings at or above `--fail-on`, 2 invalid arguments or a file that cannot be read.

## The folder

The folder holds these files, matched without regard to case:

| File | Report type |
|---|---|
| `campaigns.csv` | `Campaign` |
| `ad-groups.csv` | `AdGroup` |
| `ads.csv` | `Ad` |
| `keywords.csv` | `Keyword` |
| `sitelinks.csv` | `SitelinkAsset` |
| `conversions.csv` | `Conversion` |
| `monthly.csv` | `MonthlyAccountStats` |
| `locations.csv` | `Location` |

Other files are ignored. An absent report is not loaded, and `--map` reads one from another name, for example
`--map Campaign=accounts.csv`.

The columns of each report are listed in the
[package README](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.AdGrantsCompliance/README.md).

Every finding names its policy page and the date that page was checked. A rule whose wording the policy pages do not
fully confirm is a warning, is marked unconfirmed and carries a note in the Markdown report. The rules, their citations, the rule coverage
matrix and the open questions in the policy text are in the
[package README](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.AdGrantsCompliance/README.md#rules).

## A monthly check with a baseline

```
# first run: record what you have already seen
adgrants-lint exports --write-baseline known.json

# each month: report only what is new
adgrants-lint exports --fail-on error --baseline known.json --format markdown
```

## CI example

```yaml
- name: Ad Grants policy check
  run: adgrants-lint exports --fail-on error --format sarif > adgrants.sarif
```
