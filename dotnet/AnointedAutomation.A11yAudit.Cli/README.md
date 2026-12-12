# AnointedAutomation.A11yAudit.Cli

Jesus is King ✝️

The `anointed-a11y-audit` dotnet tool: it crawls a site, runs the native WCAG 2.2 AA rules, merges any axe-core JSON
report, writes a plain-language report and exits on the CI gate.

```bash
dotnet tool install --global AnointedAutomation.A11yAudit.Cli
anointed-a11y-audit https://example.com/ --format html --output a11y-report.html
```

The documented trial command runs as written; it writes one file per format into `--out-dir`:

```bash
anointed-a11y-audit https://example.com/ --pages --max-pages 50 --format json,md,html \
  --respect-robots --delay-ms 250 --user-agent "anointed-a11y-trial/1.0" --out-dir a11y-report
```

A run reads the site once and writes every report from that one crawl, so the files in `--out-dir` describe the same
page set and the site carries one crawl's load, not one per format.

## Options

| Option | What it does |
|---|---|
| `--format <a,b,...>` | The report format: `text`, `markdown` (or `md`), `html`, `json` or `sarif`. Text is the default. A comma list writes one report per format and needs `--out-dir`. |
| `--output <path>` | Write the one report to a file instead of the terminal. |
| `--out-dir <dir>` | Write `a11y-report.<ext>` into the directory, one file per format from one crawl (`.txt`, `.md`, `.html`, `.json`, `.sarif`). The directory is created when it does not exist. |
| `--fail-on <new\|any\|none>` | What the gate counts: the problems the baseline does not accept (the default), every problem, or none. |
| `--fail-under <n>` | How many counted problems still pass. The default is 0. |
| `--max-pages <n>` | How many pages to audit, 1 to 500. The default is 50. |
| `--pages` | Audit the pages the sitemap names. This is the default. |
| `--no-pages` | Keep the crawl to the start page and the links it reads. |
| `--respect-robots` | Obey robots.txt. This is the default. |
| `--no-respect-robots` | Read every page the crawl finds, even where robots.txt says no. |
| `--delay-ms <n>` | Wait this many milliseconds between two page reads, 0 to 600000. The default is 250, the politeness floor of #860; `--delay-ms 0` reads without a pause. |
| `--user-agent <value>` | Send this User-Agent with every read instead of the tool's own. |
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
| 1 | The run has more counted problems than `--fail-under` allows, or it read no page. |
| 2 | An argument or an input file was invalid. |

A run that read no page fails the gate, whatever `--fail-on` and `--fail-under` say, because a site the tool could not
reach is not a clean site. The summary names the pages read: `read 1 of 2 pages; ...`.

A call that cannot audit never exits 0, so a pipeline cannot read a typo as a pass. The gate summary goes to stderr and
the report to stdout, so `--format sarif > a11y.sarif` keeps the file valid.

The run log on stderr writes one line per host, in host order, then the gate summary:

```text
anointed-a11y-audit: www.example.com: 51 requests, 50 pages read, 3 paths kept out by robots.txt, 250 ms delay between pages.
anointed-a11y-audit: read 50 of 50 pages; 12 new problems ... fail-under 0: fail.
```

Each host line ends with the delay the run used: `250 ms delay between pages` by default, and `no delay between
requests` with `--delay-ms 0`.

A run the guard refused every URL for prints `0 requests sent`, so an empty log is never read as a clean crawl.

Save it with `2> run.log`, and a trial run can show that it sent requests to no other host, how many it sent, how it
paced itself and how many paths robots.txt kept out. The JSON report carries the same two skip counts in `pagesSkippedByRobots` and
`pagesSkippedByCap`.

MIT licensed. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.A11yAudit.Cli
