# AnointedAutomation.A11yAudit.Cli

Jesus is King ✝️

The `anointed-a11y` dotnet tool: it crawls a site, runs the native WCAG 2.2 AA rules, merges any axe-core JSON
report, writes the reports, and fails the build on a new problem. A baseline accepts the problems a team has agreed to
fix later, so the gate fails only on a regression.

```bash
dotnet tool install --global AnointedAutomation.A11yAudit.Cli
anointed-a11y https://example.com/ --format json,md,html --out-dir a11y --fail-on serious
```

The documented trial command runs as written; it writes one file per format into `--out-dir`:

```bash
anointed-a11y https://example.com/ --pages --max-pages 50 --format json,md,html \
  --respect-robots --delay-ms 250 --user-agent "anointed-a11y-trial/1.0" --out-dir a11y-report
```

## Options

| Option | What it does |
|---|---|
| `<url>` | The site to start from. |
| `--format <a,b,...>` | The report format: `text`, `markdown` (or `md`), `html`, `json` or `sarif`. Text is the default. A comma list writes one report per format and needs `--out-dir`. |
| `--output <path>` | Write the one report to a file instead of the terminal. |
| `--out-dir <dir>` | Write `a11y-report.<ext>` into the directory, one file per format (`.txt`, `.md`, `.html`, `.json`, `.sarif`). |
| `--fail-on <what>` | What the gate fails on: `new` counts the problems the baseline does not accept (the default), `any` counts every problem, `none` counts nothing, and an impact name (`critical`, `serious`, `moderate`, `minor`) fails the gate on a counted finding that serious or worse. |
| `--fail-under <n>` | How many counted problems still pass. The default is 0. |
| `--max-pages <n>` | How many pages to audit, 1 to 500. The default is 50. |
| `--pages` | Crawl the whole site from `<url>`: the pages the sitemap names and every same-host link. This is the default. |
| `--no-pages` | Keep the crawl to the start page and the pages the call names. |
| `--page-url <page>` | Audit one more page. Repeat the option for more. `--url` is the same option. |
| `--url-file <path>` | Read one page URL per line. Blank lines and lines that start with `#` are skipped. |
| `--concurrency <n>` | How many page reads may run at once, 1 to 16. The default is 1. A higher value reads a batch of pages together and keeps the crawl order, so the reports do not change. |
| `--respect-robots` | Obey robots.txt. This is the default. |
| `--no-respect-robots` | Read every page the crawl finds, even where robots.txt says no. |
| `--delay-ms <n>` | Wait this many milliseconds before each page read starts, after the first read of the crawl, 0 to 600000. The default is 0. |
| `--user-agent <value>` | Send this User-Agent with every read instead of the tool's own. |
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
| 1 | The run has more counted problems than `--fail-under` allows, a counted problem is as serious as `--fail-on` names, or it read no page. |
| 2 | An argument or an input file was invalid. |

A run that read no page fails the gate, whatever `--fail-on` and `--fail-under` say, because a site the tool could not
reach is not a clean site. The summary names the pages read and the score: `read 1 of 2 pages; ... , score 80.`.

A call that cannot audit never exits 0, so a pipeline cannot read a typo as a pass. The gate summary goes to stderr and
the report to stdout, so `--format sarif > a11y.sarif` keeps the file valid.

## The score and the gate

The score is 100 minus the weight of each failed finding: critical 10, serious 5, moderate 2, minor 1. A page never
scores below 0, and the site score is the whole-number mean of its page scores. A finding that needs review does not
move the score, and it never fails the gate on its own, because only a person can decide it.

A finding counts toward the gate unless the baseline holds its fingerprint. The run fails when it has more counted
problems than `--fail-under` allows, or when a counted problem is as serious as `--fail-on` names.

## The baseline

```json
{
  "tool": "anointed-a11y",
  "version": 1,
  "fingerprints": [
    "3f2c…",
    "9a71…"
  ]
}
```

One fingerprint is the lowercase hex SHA-256 of four lines: the rule id, the page path with its query and without the
host (so staging and production share one file), the selector with runs of whitespace collapsed, and a SHA-256 of the
snippet. The list is sorted and unique, and the file has no timestamp, so two runs over one site write the same bytes.

## `--format json`

The JSON holds the counts and every finding, in one fixed key order:

```json
{
  "siteUrl": "https://example.com/",
  "pagesAudited": 2,
  "pagesFailed": 0,
  "pagesSkippedByCap": 0,
  "pagesSkippedByRobots": 0,
  "needsReviewCount": 1,
  "failedByImpact": { "critical": 1, "serious": 0, "moderate": 0, "minor": 0 },
  "pages": [
    {
      "url": "https://example.com/",
      "finalUrl": "https://example.com/",
      "statusCode": 200,
      "contentType": "text/html; charset=utf-8",
      "bytesRead": 1204,
      "truncated": false,
      "failure": null,
      "findings": [
        {
          "ruleId": "img-alt",
          "status": "failed",
          "impact": "critical",
          "pageUrl": "https://example.com/",
          "path": "html > body > img:nth-of-type(1)",
          "snippet": "&lt;img src=\"logo.png\"&gt;",
          "message": "This image has no alt text. Add a short alt text that says what the image shows.",
          "line": 12,
          "column": 3,
          "source": "native"
        }
      ]
    }
  ],
  "siteFindings": []
}
```

`status` is `failed` or `needsReview`; `impact` is `critical`, `serious`, `moderate` or `minor`; `source` is `native`,
`axe` or `both`. `snippet` is HTML-escaped and cut to 200 characters.

The npm package `@anointedautomation/anointed-a11y-audit` writes the same JSON, so a pipeline can compare the two
stacks or keep one run and diff it against the next.

## The run log

The run log on stderr writes one line per host, in host order, then the gate summary:

```text
anointed-a11y-audit: www.example.com: 51 requests, 50 pages read, 3 paths kept out by robots.txt, no delay between requests.
anointed-a11y-audit: read 50 of 50 pages; 12 new problems ... fail-under 0: fail.
```

Each host line ends with the delay the run used: `250 ms delay between pages` when `--delay-ms` is set, and `no delay
between requests` when it is not.

A run the guard refused every URL for prints `0 requests sent`, so an empty log is never read as a clean crawl.

Save it with `2> run.log`, and a trial run can show that it sent requests to no other host, how many it sent, how it
paced itself and how many paths robots.txt kept out. The JSON report carries the same two skip counts in `pagesSkippedByRobots` and
`pagesSkippedByCap`.

MIT licensed. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.A11yAudit.Cli
