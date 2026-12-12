# AnointedAutomation.A11yAudit

Jesus is King ✝️

A WCAG 2.2 AA site audit for .NET with no third-party runtime dependency. It crawls a site with guarded fetching,
applies native accessibility rules to each page's HTML, imports axe-core JSON for the checks that need a browser, gates
CI on the result and writes a plain-language report for the people who own the content.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.A11yAudit`.

```csharp
using AnointedAutomation.A11yAudit;
using AnointedAutomation.A11yAudit.Crawl;
using AnointedAutomation.A11yAudit.Report;

A11ySiteResult site = await A11ySiteAuditor.RunAsync(
    "https://example.com/",
    new CrawlOptions(maxPages: 20),
    new GuardedFetcher(),
    null,
    CancellationToken.None);

File.WriteAllText("a11y-report.html", A11yReportWriter.ToHtml(site));
A11yGateResult gate = A11yGate.Evaluate(site, A11yGate.DefaultFailUnder, null);
return gate.passed ? 0 : 1;
```

## What it checks

Nineteen native rules, each with its WCAG 2.2 criterion, level, impact, plain-language help and W3C Understanding page.
`RuleRegistry.AllRules()` lists them; the CLI prints them with `--list-rules`.

| Rule | WCAG | Impact |
|---|---|---|
| `img-alt`, `input-image-alt`, `svg-name` | 1.1.1 | critical, critical, serious |
| `link-name`, `button-name`, `frame-title` | 2.4.4, 4.1.2 | serious, critical, serious |
| `form-control-label` | 1.3.1, 3.3.2, 4.1.2 | critical |
| `html-lang` | 3.1.1 | serious |
| `page-title` | 2.4.2 | serious |
| `heading-order`, `empty-heading`, `landmark-main`, `duplicate-id`, `table-header-scope` | 1.3.1 | moderate |
| `bypass-blocks` | 2.4.1 | serious |
| `target-size` | 2.5.8 | serious, needs review |
| `redundant-entry` | 3.3.7 | moderate, needs review |
| `accessible-authentication` | 3.3.8 | serious, needs review |
| `consistent-help` (site rule) | 3.2.6 | moderate |

A finding is either `Failed` or `NeedsReview`: the last three rules and the site rule cannot decide from HTML alone and
say so, so a person looks at them instead of the gate failing on them.

## Model

| Type | What it holds |
|---|---|
| `A11yRule` | A stable kebab-case id (`img-alt`), the WCAG 2.2 criteria (`1.1.1`), level A or AA, impact (`critical` to `minor`), help text and the W3C Understanding page |
| `A11yFinding` | Rule id, status, impact, page URL, selector path, escaped HTML snippet of at most 200 characters, message, source line and column, and source (native, axe or both) |
| `A11yPageResult` | The page URL, final URL, status, content type, bytes read, truncation flag, failure reason and findings |
| `A11ySiteResult` | The site URL, page results, audited and failed counts, pages the cap and robots.txt kept out, failures per impact, needs-review count and site findings |
| `A11ySiteAuditor` | `RunAsync` crawls, runs the rules, merges imported axe findings and returns one result |
| `RuleRegistry` | The one list of page and site rules, `Find(id)` and `AllRules()` |

A normal audit outcome is a typed result, never an exception: a failed rule is a finding, a failed page is an
`A11yPageResult` with `Failure` set. Invalid arguments throw `ArgumentException` naming the argument. Finding order is
source line, then column, then rule id ordinal, so the same bytes always give the same report.

## Crawler

`SiteCrawler` reads the start page, the pages the caller names, the same-host pages of `/sitemap.xml` and every
same-host link in document order, breadth first.

- `GuardedFetcher` refuses a loopback or private host on every hop, follows at most one redirect (same host only), caps
  the body at 2 MB, times out after 10 seconds and returns a typed failure instead of an exception.
- The page cap is 1 to 500 (`CrawlOptions.MaxPageCeiling`) and the default is 50.
- robots.txt is obeyed for the `*` group and for `anointed-a11y-audit`, with the longest `Allow`/`Disallow` match winning.
- Two spellings of one page fetch once: the fragment is dropped, the host is lower case and a default port is removed.

## Adding axe-core results

The kit does not bundle or wrap axe-core. It reads the JSON a run of axe-core on your machine wrote and merges its
violations and incomplete items into the same report, so a rendered-only failure such as color contrast appears next to
the native findings.

Make the file on your side with `@axe-core/cli`:

```bash
npx @axe-core/cli https://example.com/ --save axe-home.json
```

or from a script with the axe API, one result object per page. Then give the files to the tool, one option per file:

```bash
anointed-a11y-audit https://example.com/ --axe-results axe-home.json --axe-results axe-about.json
```

`AxeResultsImporter.Parse(json, fileName)` returns one `AxePageResults` per page, and
`AxeResultsImporter.Merge(site, imports)` matches a page by URL and puts the findings in the site result. An axe finding
that duplicates a native finding on the same element (same WCAG criterion, same start tag) becomes one finding with
source `Both`. A violation is `Failed` and an incomplete item is `NeedsReview`. A known axe id gets our own
plain-language text and default impact; an unknown id gets axe's `help` with "(from axe-core)"; a rule with no WCAG tag
is kept as a best-practice finding with no criterion and no level, and its rule id is `axe/<axe id>`.

axe-core is MPL-2.0; this package only reads JSON that axe produced on your machine and contains no axe-core code. The
help text of a known id is ours, written independently, and no axe rule text or test data is copied into this
repository.

## Reports, baseline and gate

- `A11yReportWriter.ToText`, `ToMarkdown` and `ToHtml` write the same numbers in plain words, and every report ends with
  the note that a static check finds many but not all problems.
- `A11yJsonReport.Write` and `A11ySarifExport.Write` write the run for a pipeline and for code scanning.
- `A11yBaseline` accepts the problems a team will fix later, and `A11yGate.Evaluate(site, failUnder, baseline)` says
  whether the run passes on its new failures.

## Reports

`A11yReportBuilder.Build(site, generatedOn)` turns one `A11ySiteResult` into the report a church secretary or a
communications volunteer can act on, and `A11yReportRenderer` writes it three ways from that one model, so the HTML,
the Markdown and the text cannot disagree:

| Renderer | Output |
|---|---|
| `A11yReportRenderer.ToHtml` | A self-contained page: `lang="en"`, a skip link, `header`, one `main`, `footer`, `h1` then `h2` then `h3`, escaped text, dark text on white and underlined links (contrast above 4.5:1), no script, no image and no external resource |
| `A11yReportRenderer.ToMarkdown` | The same sections as Markdown headings and lists |
| `A11yReportRenderer.ToText` | The same sections as plain text, for a terminal or an email |

The report has these sections, in this order:

| Section | What it says |
|---|---|
| Verdict | One paragraph: how many problems make the site hard to use, how many are urgent, and how many items need a person |
| How much it matters | The failed count of each impact, in plain words: Urgent, Important, Should fix and Nice to fix |
| Fix these first | Up to five fixes, ranked by impact weight times the number of places, divided by how hard the fix is |
| Page by page | Per page: what is wrong, where it is (the element's own text, else the heading above it, else its HTML), who it affects, the fix in a CMS, then the rule id, the WCAG criterion and the selector for a developer |
| Pages with no problems | One line with the URLs of the pages that had no finding |
| What this tool cannot check | The needs-review items grouped by rule, the pages the crawl could not read or cut short, and the criteria that need a person or a browser |

`RulePlainText` holds the words of every native rule and crawler finding of this kit: what is wrong, who it affects,
how to fix it in a CMS, and how hard the fix is (`FixEase`). A rule with no row, such as an imported axe-core result,
falls back to the finding's own message and the line "Ask your developer about this one."

Reading level: every sentence targets about grade 8 on the Flesch-Kincaid scale
(`0.39 x words / sentences + 11.8 x syllables / words - 15.59`), and `ReadingLevelTests` keeps it there by scoring every
plain-language row and every fixed report sentence at 9.0 or below.

The report is deterministic: the only date is the `generatedOn` the caller passes, the order of every section is fixed,
and user text is escaped for HTML and for Markdown.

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

## HTML parser

`HtmlDocument.Parse(html)` builds the tree every rule reads: tolerant of invalid markup, no package, and the same tree
the npm kit builds. Names are case-insensitive, attribute values may be double-quoted, single-quoted or unquoted, void
elements never take children, `<template>` subtrees are dropped, and every element keeps its 1-based source line and
column. A doctype before `<html>` does not stop the root from taking the `html` element's attributes.

## Limits

The tool reads HTML only. Color contrast, focus order, keyboard traps, target size and content on hover need a browser
and a person, so they are reported as needs review or covered by an imported axe-core run. The tool finds many but not
all WCAG failures; manual testing is still required, and the tool is not a compliance certification.

## License

MIT. See the repository's LICENSE. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.A11yAudit
