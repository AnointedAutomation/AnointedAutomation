# @anointedautomation/anointed-a11y-audit
Jesus is King ✝️

A WCAG 2.2 AA site audit for Node 20+, with one runtime dependency, `@anointedautomation/anointed-seo`: it crawls a
site through that package's guarded fetcher and crawl planner, applies native accessibility rules to each page's HTML,
imports axe-core JSON for the checks that need a browser, gates CI on the result and writes a plain-language report. It
is the npm mirror of `AnointedAutomation.A11yAudit`: the same rule ids, criteria, impacts and JSON, and every native rule
of the .NET kit ships here too, `area-alt`, `object-alt`, `empty-link`, `html-lang-valid`, the five static `aria-*`
rules, `autocomplete-valid` and `label-content-name-mismatch` included.

## Deprecation notice

Support for Node.js 20 will be removed by 2027-03-31. Upgrade to Node.js 22 or newer before then.

## Install

MIT licensed. Not published to npm yet, so `npm install @anointedautomation/anointed-a11y-audit` answers E404. Clone the
repository and run the kit from its folder:

```bash
git clone https://github.com/AnointedAutomation/AnointedAutomation.git
cd AnointedAutomation/js/anointed-a11y-audit
node scripts/link-sibling.mjs
node cli.js --help
```

`scripts/link-sibling.mjs` links the copy of `@anointedautomation/anointed-seo` in this repository, so the kit runs
without a registry install. The package installs the `anointed-a11y` command once it is published.

## Quick start

The kit audits pages you hold without a fetch, or crawls a site you name. This run needs no network:

```js
import { auditPages, buildReport, evaluateGate, renderReportText } from "./src/index.js";

const html = '<!DOCTYPE html><html lang="en"><head><title>Home</title></head><body><h1>Home</h1></body></html>';
const site = auditPages("https://example.org/", [{ url: "https://example.org/", html }]);
const gate = evaluateGate(site, 0, null);
process.stdout.write(renderReportText(buildReport(site, "2026-12-12")));
process.exitCode = gate.passed ? 0 : 1;
```

From a clone, import `./src/index.js`; once the package is published, the same exports come from
`@anointedautomation/anointed-a11y-audit`. The crawler refuses a loopback host on every hop, so a site served on
`localhost` cannot be read: point `auditSite` at a public site, or pass the pages to `auditPages`. The
[static site example](https://github.com/AnointedAutomation/AnointedAutomation/tree/master/examples/a11y-audit/static-site)
runs `auditPages` over three files.

## What it checks



The table lists every WCAG 2.2 A and AA success criterion; 4.1.1 is absent because WCAG 2.2 removed it. `checked`
means a native rule decides the criterion from the HTML, `partly` means a rule tests part of it or asks a person to
confirm, and `manual` means no static check can decide it. The table is generated from
`fixtures/a11y-audit/coverage.json`, and `Coverage_ReadmeTableMatchesJson` fails when the two differ.

<!-- coverage:start -->
| Criterion | Level | Status | Rules | Reason |
| --- | --- | --- | --- | --- |
| 1.1.1 | A | checked | img-alt, input-image-alt, svg-name, area-alt, object-alt | A native rule decides the whole criterion from the HTML. |
| 1.2.1 | A | manual |  | Needs the media and a person to hear it. |
| 1.2.2 | A | manual |  | Needs the media and a person to check the captions. |
| 1.2.3 | A | manual |  | Needs the media and a person. |
| 1.2.4 | AA | manual |  | Needs a live stream. |
| 1.2.5 | AA | manual |  | Needs the media and a person. |
| 1.3.1 | A | partly | heading-order, page-has-heading-one, empty-heading, landmark-one-main, landmark-unique, region, list, listitem, td-headers-attr, th-has-data-cells, table-caption, scope-attr-valid, form-control-label | The structure of headings, landmarks, lists, tables and labels is read from the HTML; region and table-caption ask a person. |
| 1.3.2 | A | manual |  | The reading order needs a person. |
| 1.3.3 | A | manual |  | The wording of the instructions needs a person. |
| 1.3.4 | AA | manual |  | Needs the stylesheet and a browser. |
| 1.3.5 | AA | partly | autocomplete-valid | An autocomplete value that is not an HTML field name is a failure; the purpose of a field with no autocomplete needs a person. |
| 1.4.1 | A | partly | link-in-text-block | A link inside text with no underline is flagged; the rendered colors need a browser. |
| 1.4.2 | A | manual |  | Needs the audio and a person. |
| 1.4.3 | AA | manual |  | Needs the rendered colors, so a browser or axe-core. |
| 1.4.4 | AA | partly | meta-viewport | A viewport that blocks zoom is a failure; real text resize needs a browser. |
| 1.4.5 | AA | manual |  | Needs a person to look at the page. |
| 1.4.10 | AA | manual |  | Needs a browser at a narrow width. |
| 1.4.11 | AA | manual |  | Needs the rendered colors. |
| 1.4.12 | AA | manual |  | Needs a browser and the injected stylesheet. |
| 1.4.13 | AA | manual |  | Needs a pointer or a key press. |
| 2.1.1 | A | manual |  | Needs a key press and a person. |
| 2.1.2 | A | manual |  | Needs the running page. |
| 2.1.4 | A | manual |  | Needs a key press. |
| 2.2.1 | A | checked | meta-refresh | A native rule decides the whole criterion from the HTML. |
| 2.2.2 | A | checked | blink, marquee | A native rule decides the whole criterion from the HTML. |
| 2.3.1 | A | manual |  | Needs a person to watch the page. |
| 2.4.1 | A | checked | bypass, skip-link-target | A native rule decides the whole criterion from the HTML. |
| 2.4.2 | A | checked | page-title | A native rule decides the whole criterion from the HTML. |
| 2.4.3 | A | checked | tabindex | A native rule decides the whole criterion from the HTML. |
| 2.4.4 | A | checked | link-name, empty-link | A native rule decides the whole criterion from the HTML. |
| 2.4.5 | AA | manual |  | Needs the whole site and a person. |
| 2.4.6 | AA | partly | page-has-heading-one, empty-heading | A page with no h1 and an empty heading are failures; whether the words describe the content needs a person. |
| 2.4.7 | AA | manual |  | Needs a browser. |
| 2.4.11 | AA | partly | focus-not-obscured | A fixed or sticky bar is flagged; whether it covers the focus needs a browser. |
| 2.5.1 | A | manual |  | Needs a pointer and a person. |
| 2.5.2 | A | manual |  | Needs a pointer. |
| 2.5.3 | A | partly | label-content-name-mismatch | A name that does not hold the words the control shows is a failure; a name built from an image needs a person. |
| 2.5.4 | A | manual |  | Needs a device that moves. |
| 2.5.7 | AA | partly | dragging-movements | A draggable element is flagged; whether an alternative control exists needs a person. |
| 2.5.8 | AA | partly | target-size | An inline size below 24 by 24 pixels is a failure; the rendered size needs a browser. |
| 3.1.1 | A | checked | html-lang, html-lang-valid | A native rule decides the whole criterion from the HTML. |
| 3.1.2 | AA | partly | html-lang-valid | A lang value that is not a BCP 47 tag is a failure; whether the right language is set needs a person. |
| 3.2.1 | A | manual |  | Needs a browser. |
| 3.2.2 | A | manual |  | Needs a browser. |
| 3.2.3 | AA | manual |  | Needs a person to compare the pages. |
| 3.2.4 | AA | manual |  | Needs a person to compare the pages. |
| 3.2.6 | A | checked | consistent-help | A native rule decides the whole criterion from the HTML. |
| 3.3.1 | A | manual |  | Needs a failed submit. |
| 3.3.2 | A | partly | form-control-label | A field with no label is a failure; whether the label explains the input needs a person. |
| 3.3.3 | AA | manual |  | Needs a failed submit. |
| 3.3.4 | AA | manual |  | Needs a real submission. |
| 3.3.7 | A | partly | redundant-entry | Two fields that ask for the same detail are flagged; the whole flow needs a person. |
| 3.3.8 | AA | partly | accessible-authentication | autocomplete="off" and a blocked paste are failures; other sign-in methods need a person. |
| 4.1.2 | A | checked | frame-title, button-name, link-name, form-control-label, duplicate-id, aria-valid-attr, aria-valid-attr-value, aria-required-attr, aria-allowed-role, aria-hidden-focusable | A native rule decides the whole criterion from the HTML. |
| 4.1.3 | AA | manual |  | Needs the running page and a screen reader. |
<!-- coverage:end -->

### What it cannot check

The kit reads HTML. It never opens a browser, so every check that needs the rendered page reports a review for a
person: colour contrast, text resize, reflow, focus order and the focus ring, keyboard traps, pointer gestures, the
rendered target size, motion and the quality of alt text or captions. Media, live streams and real form submissions
need a person too.

The coverage table below marks those criteria `manual` or `partly`, and the report lists each needs-review item in its
last section, so a run never hides the work a person still has to do. Importing axe-core results adds the rendered
checks axe can make; it still does not replace a keyboard pass or a screen reader pass, and no automated check is a
compliance certification.

### Native rules vs axe

The native rules read the HTML this kit parses. They need no browser, they give the same answer on every machine, and
they cover what a parser can decide: a missing `alt`, a skipped heading level, an unlabelled field, a bad `lang`
value, a duplicate `id`, a broken `aria-*` reference and so on.

axe-core decides more, but it needs a browser. This kit does not bundle or wrap it; it reads the JSON a run of axe-core
wrote on your machine and merges those findings into the same report, so one report carries both.

This tool does not include or modify axe-core. It can read the JSON that axe-core (MPL-2.0) writes when you run axe
yourself. Reading that JSON places no license duty on your code.

## CLI reference

From a clone, the command is `node cli.js`:

```bash
node cli.js https://example.com/ --format html --output a11y-report.html
```

The package installs `anointed-a11y` once it is published, and `node cli.js` runs the same code. Both answer the same
options and exit codes.

| Option | What it does |
|---|---|
| `--format <text\|markdown\|html\|json\|sarif>` | The report format. Text is the default. |
| `--output <path>` | Write the report to a file instead of the terminal. |
| `--fail-under <n>` | How many new problems still pass. The default is 0. |
| `--max-pages <n>` | How many pages to audit, 1 to 500. The default is 50. |
| `--delay-ms <n>` | Wait this many milliseconds before every page read but the first, 0 to 600000. The default is 250, the politeness floor of #860; `--delay-ms 0` reads without a pause. |
| `--url <page>` | Audit one more page. Repeat the option for more. |
| `--axe-results <path>` | Merge an axe-core JSON result. Repeat the option for one file per page. |
| `--baseline <path>` | Do not count the problems this baseline accepts. |
| `--write-baseline <path>` | Write this run's problems as a baseline file. |
| `--list-rules` | List every rule, its WCAG criterion and its impact. |

Every read after the first waits 250 ms by default, so a crawl is polite to a site the tool does not own, and the
summary line names the pacing: `250 ms delay between pages` or `no delay between requests`. Exit code 0 is a pass, 1 is
a gate failure and 2 is a bad argument, the same codes as the .NET tool. A run that read no
page is a gate failure whatever `--fail-under` says, and the summary names the pages read: `read 1 of 2 pages; ...`.

## Baseline workflow

A baseline is the set of problems a team accepts for now. Write it once, commit it, and every later run fails only on a
problem the baseline does not hold.

```bash
node cli.js https://example.com/ --write-baseline a11y-baseline.json
git add a11y-baseline.json
node cli.js https://example.com/ --baseline a11y-baseline.json
```

The file holds the rule id, the page and the selector path of each accepted finding, with `"{version}": 1` as its
format. Needs-review items are not failures, so they never enter the baseline. A fixed problem drops out of the list,
and a new problem on a known element is not hidden by an old entry. `parseBaseline`, `baselineFromSite` and
`evaluateGate` do the same from code.

## CI examples

A generic shell step, from a checkout of this repository:

```bash
node js/anointed-a11y-audit/scripts/link-sibling.mjs
node js/anointed-a11y-audit/cli.js https://example.com/ --format sarif > a11y.sarif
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
      - uses: actions/setup-node@v4
        with:
          node-version: 20
      - run: node js/anointed-a11y-audit/scripts/link-sibling.mjs
      - run: node js/anointed-a11y-audit/cli.js https://example.com/ --format sarif --output a11y.sarif
      - if: always()
        uses: github/codeql-action/upload-sarif@v3
        with:
          sarif_file: a11y.sarif
```

The gate summary goes to stderr and the report to stdout, so `--format sarif > a11y.sarif` keeps the file valid.
Replace `example.com` with your own site.

## Report samples

`renderReportMarkdown` writes the plain-language report a content owner acts on. This excerpt is the report for the
fixture page `fixtures/a11y-audit/pages/church-home.html`:

```markdown
# Accessibility report

Site: https://example.org/
Checked on: 2026-12-12

## What we found

Your site has 2 problems that make it hard for some visitors to use; 1 is urgent. 3 more need a person to look at them.

## How much it matters

- Urgent: 1
- Important: 0
- Should fix: 1
- Nice to fix: 0

## Fix these first

1. **This photo has no description.** 1 place. In your page editor, click the photo, open its settings and type a short description in the Alt text box.
2. **The headings jump a level, for example from Heading 2 to Heading 4.** 1 place. In your page editor, change the level so each heading is one step below the one above it.
```

## Release notes

The version is in `package.json`; its notes are on the repository's
[releases page](https://github.com/AnointedAutomation/AnointedAutomation/releases). The rule registry and the coverage
rows are the two tables a minor release can extend.

## Library

```js
import { auditSite, evaluatePage, toMarkdown } from "@anointedautomation/anointed-a11y-audit";

// Pages already in hand: no fetch, no crawl.
const findings = evaluatePage(html, { pageUrl: "https://example.com/", truncated: false });

const site = await auditSite("https://example.com/", { maxPages: 20 });
console.log(toMarkdown(site));
```

| Export | What it does |
|---|---|
| `evaluatePage(html, context)` | Runs every page rule on one page |
| `evaluateSite(pages)` | Runs the site rules over every page |
| `auditPages(siteUrl, pages)` | Audits pages in hand, offline, and returns the site result |
| `auditSite(startUrl, options)` | Crawls, runs the rules, merges `options.axeImports` and returns the site result |
| `crawlSite(startUrl, options)` | Crawls only, with the page cap, robots.txt, the sitemap, the same-host rule and the `delayMs` wait |
| `parseAxeResults(json, fileName)`, `mergeAxeResults(site, imports)` | Reads axe-core output and merges it into one report |
| `toText`, `toMarkdown`, `toHtml`, `toJson` | The run report in four formats |
| `toSarif(site)` | The run as SARIF 2.1.0, for GitHub code scanning and other SARIF readers |
| `runA11yCli(argv, io)`, `parseCliArgs(argv)`, `CLI_EXIT`, `CLI_USAGE` | The command itself, callable from a script or a test; `runA11yCli` returns the exit code and never calls `process.exit` |
| `pageScore(page)`, `siteScore(site)`, `fingerprint(finding)` | The score of a run and the stable identity of one finding |
| `buildReport(site, date)`, `renderReportText`, `renderReportMarkdown`, `renderReportHtml` | The plain-language report a content owner acts on: verdict, top five fixes, page by page, what the tool cannot check |
| `plainText`, `allPlainText`, `FixEase`, `countSyllables`, `fleschKincaidGrade` | The words per rule and the reading-level check behind them |
| `parseBaseline`, `baselineFromSite`, `evaluateGate` | The baseline and the CI gate |
| `ruleRegistry` | The one list of rules, `find(id)` and `allRules()` |
| `setLogger`, `resetLogger`, `logWarning`, `logError` | The log sink: every caught failure writes one line at Warning or higher, with the id of the call, before it is handled |

## The command as a module

`cli.js` at the package root is only the `bin`. The command lives in `src/cli.js` in the shape of `anointed-seo`, so a
build script or a test calls the same code the command runs:

```js
import { CLI_EXIT, parseCliArgs, runA11yCli } from "@anointedautomation/anointed-a11y-audit";

const options = parseCliArgs(["https://example.com/", "--format", "json"]);
const status = await runA11yCli(["https://example.com/", "--fail-under", "0"], { stdout: process.stdout, stderr: process.stderr });
if (status !== CLI_EXIT.Passed) {
  process.exitCode = status;
}
```

A bad option throws `CliArgumentError` with the option's name, the command writes the message and `CLI_USAGE` to stderr
and returns 2, and `io.fetcher` lets a test run a whole audit without a network read. Exit codes are 0 pass, 1 gate
failure and 2 invalid arguments, the same as the .NET tool.

## Score and fingerprint

`pageScore(page)` is 100 minus the weight of each failed finding on the page, floored at 0, and `siteScore(site)` is the
mean of its page scores, rounded; a site with no page scores 0. The weights are `SCORE_WEIGHTS`: critical 10, serious 5,
moderate 2, minor 1. A finding that needs review never lowers the score, because no rule has called it a failure.
`fingerprint(finding)` is the SHA-256 of the rule id, page URL, path and snippet, so the same problem has the same
fingerprint on the next run even when a page edit moved its line. The report formats do not carry the score, so the byte
parity with the .NET report is unchanged; the .NET score arrives with its own issue.

The two stacks share the fixtures and the expected finding sequence in `test/fixtures/`, and both test suites read
them, so a rule that changes on one side fails the other side's test. The report snapshots in `test/fixtures/reports/`
come from the .NET suite, and this kit must render them byte for byte.

## Parity with the .NET package

| .NET (`AnointedAutomation.A11yAudit`) | npm (`@anointedautomation/anointed-a11y-audit`) |
|---|---|
| `RuleRegistry` | `ruleRegistry` (`find`, `allRules`) |
| `A11yEngine.EvaluatePage` / `EvaluateSite` | `evaluatePage` / `evaluateSite` |
| `A11ySiteAuditor.RunAsync` | `auditSite` |
| `SiteCrawler` / `GuardedFetcher` | `crawlSite` / `createGuardedFetch` |
| `AxeResultsImporter.Parse` / `Merge` | `parseAxeResults` / `mergeAxeResults` |
| `A11yReportWriter.ToText` / `ToMarkdown` / `ToHtml`, `A11yJsonReport.Write` | `toText` (`src/report-text.js`) / `toMarkdown` (`src/report-md.js`) / `toHtml` (`src/report-html.js`) / `toJson` (`src/report.js`), over `src/report-common.js` |
| `A11ySarifExport.Write` | `toSarif` |
| `A11yReportBuilder.Build` | `buildReport` |
| `A11yReportRenderer.ToText` / `ToMarkdown` / `ToHtml` | `renderReportText` / `renderReportMarkdown` / `renderReportHtml` |
| `RulePlainText` | `plainText`, `allPlainText`, `hasPlainText` |
| `FixEase` | `FixEase` |
| `ReadingLevel` | `countSyllables`, `countWords`, `fleschKincaidGrade` |
| `A11yBaseline`, `A11yGate` | `parseBaseline`, `baselineFromFindings`, `baselineFromSite` (`src/baseline.js`), `evaluateGate` (`src/gate.js`) |
| the command (`Program` / `SeoCli`) | `parseCliArgs`, `runA11yCli`, `CLI_EXIT`, `CLI_USAGE`, `CliArgumentError` (`src/cli.js`); the root `cli.js` is the `bin` |
| the #856 score and fingerprint (no .NET class yet) | `pageScore`, `siteScore`, `SCORE_WEIGHTS`, `impactWeight`, `fingerprint` (`src/score.js`) |

The rule ids, the WCAG criteria, the impacts, the messages, the plain-language text, the report layouts and the JSON
are the same on both sides, and the numeric enum values equal the .NET enums.

A malformed transport answer, a page list that is not a list of URLs and a malformed axe results file fail fast with a
`TypeError` or an `AxeImportError`; the kit never reads them as an empty page or an empty list. `setLogger` routes the log
lines of the kit to the logger of the app; the default writes them to the console.

## Adding axe-core results

The kit does not bundle or wrap axe-core. It reads the JSON a run of axe-core on your machine wrote and merges its
violations and incomplete items into the same report, so a rendered-only failure such as color contrast appears next to
the native findings.

Make the file on your side with `@axe-core/cli`:

```bash
npx @axe-core/cli https://example.com/ --save axe-home.json
anointed-a11y https://example.com/ --axe-results axe-home.json
```

or call the library: `parseAxeResults(json, fileName)` returns one result per page and `mergeAxeResults(site, imports)`
matches a page by URL. An axe finding that duplicates a native finding on the same element (same WCAG criterion, same
start tag) becomes one finding with source `Both`; a violation is `Failed` and an incomplete item is `NeedsReview`. A
known axe id gets our own plain-language text and default impact, an unknown id gets axe's `help` with "(from
axe-core)", and a rule with no WCAG tag stays as a best-practice finding with no criterion and no level. The rule id of
an imported finding is `axe/<axe id>`.

axe-core is MPL-2.0; this package only reads JSON that axe produced on your machine and contains no axe-core code. The
help text of a known id is ours, written independently, and no axe rule text or test data is copied into this
repository.

## Limits

The tool reads HTML only. Color contrast, focus order, keyboard traps, target size and content on hover need a browser
and a person. The tool finds many but not all WCAG failures; manual testing is still required, and the tool is not a
compliance certification.

## License

MIT. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/js/anointed-a11y-audit
