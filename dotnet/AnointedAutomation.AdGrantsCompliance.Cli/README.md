# AnointedAutomation.AdGrantsCompliance.Cli

Jesus is King ✝️

The `anointed-adgrants` dotnet tool. It reads the CSV exports a person downloads from Google Ads, runs the Google Ad
Grants policy rules offline and writes a compliance report. No API, no OAuth, no network, no changes to the account.

```
dotnet tool install --global AnointedAutomation.AdGrantsCompliance.Cli
anointed-adgrants --dir exports [--json] [--fail-on error|warning|none]
```

| Flag | What it does |
|---|---|
| `--dir <folder>` | The folder with the exports. Required. |
| `--json` | Write JSON instead of text. |
| `--fail-on <level>` | `error` (default), `warning` or `none`: the CI gate fails on that severity or above. |
| `--help` | Show the usage text. |

Exit codes: 0 the gate passed, 1 the gate failed, 2 invalid arguments or an export that cannot be read.

The folder holds `campaigns.csv`, `ad-groups.csv`, `ads.csv`, `keywords.csv`, `locations.csv`, `sitelinks.csv` and
`performance.csv`. Their columns are listed in the
[package README](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.AdGrantsCompliance/README.md).

Every finding names its policy page and the date that page was checked. The two rules whose wording the policy pages do
not fully confirm are warnings and are marked `[unconfirmed wording]`. The rules, their citations, the rule coverage
matrix and the open questions in the policy text are in the
[package README](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.AdGrantsCompliance/README.md#rules).

Exit code 2 also covers a folder where one of the seven files is missing, because all seven are read on every run.

## CI example

```yaml
- name: Ad Grants policy check
  run: anointed-adgrants --dir exports/ad-grants --fail-on error
```
