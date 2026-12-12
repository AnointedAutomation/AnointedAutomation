# AnointedAutomation.A11yAudit.Cli

Jesus is King ✝️

The `anointed-a11y-audit` dotnet tool: it crawls a site, runs the native WCAG 2.2 AA rules, merges any axe-core JSON
report, writes a plain-language report and exits on the CI gate.

```bash
dotnet tool install --global AnointedAutomation.A11yAudit.Cli
anointed-a11y-audit https://example.com/ --format html --output a11y-report.html
```

## Options

| Option | What it does |
|---|---|
| `--format <text\|markdown\|html\|json\|sarif>` | The report format. Text is the default. |
| `--output <path>` | Write the report to a file instead of the terminal. |
| `--fail-under <n>` | How many new problems still pass. The default is 0. |
| `--max-pages <n>` | How many pages to audit, 1 to 500. The default is 50. |
| `--url <page>` | Audit one more page. Repeat the option for more. |
| `--axe-results <path>` | Merge an axe-core JSON result. Repeat the option for one file per page. |
| `--baseline <path>` | Do not count the problems this baseline accepts. |
| `--write-baseline <path>` | Write this run's problems as a baseline file. |
| `--list-rules` | List every rule, its WCAG criterion and its impact. |
| `--help`, `-h` | Show the help. |
| `--version` | Show the version. |

## Exit codes

| Code | Meaning |
|---|---|
| 0 | The run passes the gate, or the call asked for help, version or the rule list. |
| 1 | The run has more new problems than `--fail-under` allows, or it read no page. |
| 2 | An argument or an input file was invalid. |

A run that read no page fails the gate, whatever `--fail-under` says, because a site the tool could not reach is not a
clean site. The summary names the pages read: `read 1 of 2 pages; ...`.

A call that cannot audit never exits 0, so a pipeline cannot read a typo as a pass. The gate summary goes to stderr and
the report to stdout, so `--format sarif > a11y.sarif` keeps the file valid.

MIT licensed. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.A11yAudit.Cli
