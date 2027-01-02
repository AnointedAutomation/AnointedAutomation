# AnointedAutomation.A11yAudit.Cli
Jesus is King ✝️

The `anointed-a11y-audit` dotnet tool: it crawls a site, runs the WCAG 2.2 AA rules of
`AnointedAutomation.A11yAudit`, merges any axe-core JSON report, writes a plain-language report and exits on the CI
gate. It reads HTML only; color contrast, keyboard use and the other rendered checks need a browser, an imported axe
run or a person.

## Install

MIT licensed. Needs the .NET 10 SDK.

```bash
dotnet tool install --global AnointedAutomation.A11yAudit.Cli
anointed-a11y-audit --version
```

## Quick start

```bash
anointed-a11y-audit https://example.com/ --format html --output a11y-report.html
```

The documented trial command runs as written; it writes one file per format into `--out-dir`:

```bash
anointed-a11y-audit https://example.com/ --pages --max-pages 50 --format json,md,html \
  --respect-robots --delay-ms 250 --user-agent "anointed-a11y-trial/1.0" --out-dir a11y-report
```

A run reads the site once and writes every report from that one crawl, so the files in `--out-dir` describe the same
page set and the site carries one crawl's load, not one per format.

The crawler refuses a loopback or private host on every hop, so a site served on `localhost` cannot be read. Point the
tool at a public site. To audit pages you already hold, call the library's `A11yEngine.EvaluatePage`, as the
[static site example](https://github.com/AnointedAutomation/AnointedAutomation/tree/master/examples/a11y-audit/static-site)
does.

## What it checks

The tool prints the rule list with `--list-rules`: every rule id, its WCAG 2.2 criterion and its impact. The library
README carries the rule table and the coverage table that shows which of the 55 level A and AA criteria a native rule
decides, which it partly tests and which need a person:
[AnointedAutomation.A11yAudit](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.A11yAudit/README.md).

## What it cannot check

The tool reads HTML. It never opens a browser, so colour contrast, text resize, reflow, focus order and the focus ring,
keyboard traps, pointer gestures, the rendered target size, motion and the quality of alt text or captions need a
person. Media, live streams and real form submissions need a person too. A finding that needs a person is reported as
needs review, never as a pass, and the report names each one. Importing axe-core results adds the rendered checks axe
can make; it does not replace a keyboard pass or a screen reader pass, and no automated check is a compliance
certification.

## Native rules vs axe

The native rules read the HTML the kit parses, so they need no browser and answer the same on every machine. axe-core
decides more, but it needs a browser. This tool does not bundle or wrap axe-core; it reads the JSON a run of axe-core
wrote on your machine and merges those findings into the same report.

This tool does not include or modify axe-core. It can read the JSON that axe-core (MPL-2.0) writes when you run axe
yourself. Reading that JSON places no license duty on your code.

## CLI reference

Usage: `anointed-a11y-audit <url> [--options]`.

| Option | What it does |
|---|---|
| `--format <a,b,...>` | The report format: `text`, `markdown` (or `md`), `html`, `json` or `sarif`. Text is the default. A comma list writes one report per format and needs `--out-dir`. |
| `--output <path>` | Write the one report to a file instead of the terminal. `--out` is an alias. |
| `--out-dir <dir>` | Write `a11y-report.<ext>` into the directory, one file per format from one crawl (`.txt`, `.md`, `.html`, `.json`, `.sarif`). The directory is created when it does not exist. |
| `--fail-on <mode>` | What the gate counts: `new` (not in baseline, default), `any`, `none`, or an impact threshold `critical`, `serious`, `moderate`, `minor` (counts failed findings at or above that impact). |
| `--fail-under <n>` | How many counted problems still pass. The default is 0. |
| `--max-pages <n>` | How many pages to audit, 1 to 500. The default is 50. |
| `--pages` | Audit the pages the sitemap names. This is the default. |
| `--page-url <url>` | Audit one more page. Repeat the option for more. Alias of `--url`. |
| `--url-file <path>` | Audit the URLs in a file, one per line; `#` comments and blank lines are ignored. |
| `--no-pages` | Keep the crawl to the start page and the links it reads. |
| `--respect-robots` | Obey robots.txt. This is the default. |
| `--no-respect-robots` | Read every page the crawl finds, even where robots.txt says no. |
| `--delay-ms <n>` | Wait this many milliseconds between two page reads, 0 to 600000. The default is 250, the politeness floor of #860; `--delay-ms 0` reads without a pause. |
| `--concurrency <n>` | Accepted for compatibility (1 to 16). |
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

## JSON output (`--format json`)

The JSON report is the machine-readable site result (same shape as the npm kit). Top-level fields:

- `siteUrl` (string)
- `pagesAudited` (number)
- `pagesFailed` (number)
- `pagesSkippedByCap` (number)
- `pagesSkippedByRobots` (number)
- `needsReviewCount` (number)
- `failedByImpact` (object): `critical`, `serious`, `moderate`, `minor` (numbers)
- `pages` (array): each has `url`, `finalUrl`, `statusCode`, `contentType`, `bytesRead`, `truncated`, `failure`, `findings`
- `siteFindings` (array)

Each finding has: `ruleId`, `status` (`failed`|`needsReview`), `impact` (`critical`|`serious`|`moderate`|`minor`), `pageUrl`, `path`, `snippet`, `message`, `line`, `column`, `source` (`native`|`axe`). |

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

## Baseline workflow

A baseline is the set of problems a team accepts for now. Write it once, commit it, and every later run fails only on a
problem the baseline does not hold.

```bash
anointed-a11y-audit https://example.com/ --write-baseline a11y-baseline.json
git add a11y-baseline.json
anointed-a11y-audit https://example.com/ --baseline a11y-baseline.json
```

The file holds the rule id, the page and the selector path of each accepted finding, with `"{version}": 1` as its
format. Needs-review items are not failures, so they never enter the baseline. A fixed problem drops out of the list,
and a new problem on a known element is not hidden by an old entry. `--fail-on new` is the default; `--fail-on any`
ignores the baseline and counts every problem.

## CI examples

A generic shell step works in any pipeline that can install a dotnet tool:

```bash
dotnet tool install --global AnointedAutomation.A11yAudit.Cli
anointed-a11y-audit https://example.com/ --pages --fail-under 0 --format sarif > a11y.sarif
```

A GitHub Actions job that fails on a new problem and uploads the SARIF file to the code scanning tab:

```yaml
name: Accessibility
on: [push, pull_request]
jobs:
  a11y:
    runs-on: ubuntu-24.04
    permissions:
      contents: read
      security-events: write
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '10.x'
      - run: dotnet tool install --global AnointedAutomation.A11yAudit.Cli
      - run: anointed-a11y-audit https://example.com/ --pages --format sarif --output a11y.sarif
      - if: always()
        uses: github/codeql-action/upload-sarif@v3
        with:
          sarif_file: a11y.sarif
```

Replace `example.com` with your own site.

## Report samples

`--format text` prints the plain-language report a content owner acts on:

```text
ACCESSIBILITY REPORT
====================
Site: https://example.org/
Checked on: 2026-12-12

WHAT WE FOUND
-------------
Your site has 2 problems that make it hard for some visitors to use; 1 is urgent. 3 more need a person to look at them.

HOW MUCH IT MATTERS
-------------------
Urgent: 1
Important: 0
Should fix: 1
Nice to fix: 0

FIX THESE FIRST
---------------
1. This photo has no description. 1 place.
   In your page editor, click the photo, open its settings and type a short description in the Alt text box.
2. The headings jump a level, for example from Heading 2 to Heading 4. 1 place.
   In your page editor, change the level so each heading is one step below the one above it.
```

The excerpt is the report for the fixture page `fixtures/a11y-audit/pages/church-home.html`. `--format markdown`,
`html`, `json` and `sarif` carry the same numbers and the same order.

## Release notes

The version and its notes are on the package page
([NuGet](https://www.nuget.org/packages/AnointedAutomation.A11yAudit.Cli)) and the repository tags
([releases](https://github.com/AnointedAutomation/AnointedAutomation/releases)). The option table follows the tool's
usage text, so a flag that is not listed here is not accepted.

Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.A11yAudit.Cli
