# @anointedautomation/anointed-a11y-audit

Jesus is King ✝️

A WCAG 2.2 AA site audit for Node 20+ with no runtime dependency: it crawls a site with guarded fetching, applies native
accessibility rules to each page's HTML, imports axe-core JSON for the checks that need a browser, gates CI on the result
and writes a plain-language report. It is the npm mirror of `AnointedAutomation.A11yAudit`: the same rule ids, criteria,
impacts and JSON.

MIT licensed. Installs with `npm install @anointedautomation/anointed-a11y-audit`.

## Command line

```bash
npx @anointedautomation/anointed-a11y-audit https://example.com/ --format html --output a11y-report.html
```

| Option | What it does |
|---|---|
| `--format <text\|markdown\|html\|json>` | The report format. Text is the default. |
| `--output <path>` | Write the report to a file instead of the terminal. |
| `--fail-under <n>` | How many new problems still pass. The default is 0. |
| `--max-pages <n>` | How many pages to audit, 1 to 500. The default is 50. |
| `--url <page>` | Audit one more page. Repeat the option for more. |
| `--axe <path>` | Merge the violations of an axe-core JSON report. |
| `--baseline <path>` | Do not count the problems this baseline accepts. |
| `--write-baseline <path>` | Write this run's problems as a baseline file. |
| `--list-rules` | List every rule, its WCAG criterion and its impact. |

Exit code 0 is a pass, 1 is a gate failure and 2 is a bad argument, the same codes as the .NET tool.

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
| `auditSite(startUrl, options)` | Crawls, runs the rules, merges imported axe findings and returns the site result |
| `crawlSite(startUrl, options)` | Crawls only, with the page cap, robots.txt, the sitemap and the same-host rule |
| `importAxe(json, pageUrl)`, `mergeFindings(native, imported)` | Reads axe-core output and merges it into one report |
| `toText`, `toMarkdown`, `toHtml`, `toJson` | The plain-language report in four formats |
| `parseBaseline`, `baselineFromSite`, `evaluateGate` | The baseline and the CI gate |
| `ruleRegistry` | The one list of rules, `find(id)` and `allRules()` |
| `setLogger`, `resetLogger`, `logWarning`, `logError` | The log sink: every caught failure writes one line at Warning or higher, with the id of the call, before it is handled |

The two stacks share the fixtures and the expected finding sequence in `test/fixtures/`, and both test suites read
them, so a rule that changes on one side fails the other side's test.

A malformed transport answer, a page list that is not a list of URLs and a malformed imported finding fail fast with a
`TypeError`; the kit never reads them as an empty page or an empty list. `setLogger` routes the log lines of the kit to
the logger of the app; the default writes them to the console.

## WCAG 2.2 coverage

The table lists every WCAG 2.2 A and AA success criterion; 4.1.1 is absent because WCAG 2.2 removed it. `checked`
means a native rule decides the criterion from the HTML, `partly` means a rule tests part of it or asks a person to
confirm, and `manual` means no static check can decide it. The table is generated from
`fixtures/a11y-audit/coverage.json`, and `Coverage_ReadmeTableMatchesJson` fails when the two differ.

<!-- coverage:start -->
| Criterion | Level | Status | Rules |
| --- | --- | --- | --- |
| 1.1.1 | A | checked | img-alt, input-image-alt, svg-name |
| 1.2.1 | A | manual |  |
| 1.2.2 | A | manual |  |
| 1.2.3 | A | manual |  |
| 1.2.4 | AA | manual |  |
| 1.2.5 | AA | manual |  |
| 1.3.1 | A | checked | heading-order, empty-heading, landmark-main, duplicate-id, table-header-scope, form-control-label |
| 1.3.2 | A | manual |  |
| 1.3.3 | A | manual |  |
| 1.3.4 | AA | manual |  |
| 1.3.5 | AA | manual |  |
| 1.4.3 | AA | manual |  |
| 1.4.4 | AA | manual |  |
| 1.4.5 | AA | manual |  |
| 1.4.10 | AA | manual |  |
| 1.4.11 | AA | manual |  |
| 1.4.12 | AA | manual |  |
| 1.4.13 | AA | manual |  |
| 2.1.1 | A | manual |  |
| 2.1.2 | A | manual |  |
| 2.1.4 | A | manual |  |
| 2.2.1 | A | manual |  |
| 2.2.2 | A | manual |  |
| 2.3.1 | A | manual |  |
| 2.4.1 | A | checked | bypass-blocks |
| 2.4.2 | A | checked | page-title |
| 2.4.3 | A | manual |  |
| 2.4.4 | A | checked | link-name |
| 2.4.5 | AA | manual |  |
| 2.4.6 | AA | manual |  |
| 2.4.7 | AA | manual |  |
| 2.4.11 | AA | manual |  |
| 2.4.12 | AA | manual |  |
| 2.5.1 | A | manual |  |
| 2.5.2 | A | manual |  |
| 2.5.3 | A | manual |  |
| 2.5.4 | A | manual |  |
| 2.5.7 | AA | manual |  |
| 2.5.8 | AA | partly | target-size |
| 3.1.1 | A | checked | html-lang |
| 3.1.2 | AA | manual |  |
| 3.2.1 | A | manual |  |
| 3.2.2 | A | manual |  |
| 3.2.3 | AA | manual |  |
| 3.2.4 | AA | manual |  |
| 3.2.6 | A | checked | consistent-help |
| 3.3.1 | A | manual |  |
| 3.3.2 | A | partly | form-control-label |
| 3.3.3 | AA | manual |  |
| 3.3.4 | AA | manual |  |
| 3.3.7 | A | partly | redundant-entry |
| 3.3.8 | AA | partly | accessible-authentication |
| 4.1.2 | A | checked | frame-title, button-name, link-name, form-control-label |
| 4.1.3 | AA | manual |  |
<!-- coverage:end -->

## Limits

The tool reads HTML only. Color contrast, focus order, keyboard traps, target size and content on hover need a browser
and a person. The tool finds many but not all WCAG failures; manual testing is still required, and the tool is not a
compliance certification.

## License

MIT. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/js/anointed-a11y-audit
