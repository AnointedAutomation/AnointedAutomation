# AnointedAutomation.A11yAudit
Jesus is King ✝️

A WCAG 2.2 AA site audit for .NET with no third-party runtime dependency. It crawls a site with guarded fetching,
applies native accessibility rules to each page's HTML, imports axe-core JSON for the checks that need a browser, gates
CI on the result and writes a plain-language report for the people who own the content.

## Install

MIT licensed. Targets net10.0 and needs the .NET 10 SDK. The checks call no third-party package, only the BCL and
`System.Text.Json`.

```bash
dotnet add package AnointedAutomation.A11yAudit
```

## Quick start

The audit returns one typed result. A page the fetch could not read is a result with `Failure` set, so a normal audit
outcome is never an exception. Run this from a console project, a test or a checkout:

```csharp
using System.IO;
using System.Threading;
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

The same run as a one-line command is in [CLI reference](#cli-reference). A crawler that refuses a loopback host is
working as designed: point it at a public site, or audit pages in hand with `A11yEngine.EvaluatePage`.

## What it checks

Forty-six native page rules and one site rule, each with its WCAG 2.2 criterion, level, impact, plain-language help
and W3C Understanding page. `RuleRegistry.AllRules()` lists them; the CLI prints them with `--list-rules`.
Eleven of them (`area-alt`, `object-alt`, `empty-link`, `html-lang-valid`, the five static `aria-*` rules,
`autocomplete-valid` and `label-content-name-mismatch`) landed with #852. The npm kit carries them too since #916, so
`fixtures/a11y-audit/native-only-rules.json` holds no rule and both stacks read every rule fixture.

| Rule | WCAG | Impact |
|---|---|---|
| `img-alt`, `input-image-alt`, `svg-name` | 1.1.1 | critical, critical, serious |
| `area-alt`, `object-alt` | 1.1.1 | critical, serious |
| `heading-order`, `landmark-one-main`, `landmark-unique`, `empty-heading` | 1.3.1, 2.4.6 | moderate |
| `page-has-heading-one` | 1.3.1, 2.4.6 | moderate |
| `region` | 1.3.1 | minor, needs review |
| `list`, `listitem`, `th-has-data-cells`, `td-headers-attr` | 1.3.1 | serious |
| `table-caption` | 1.3.1 | minor, needs review |
| `scope-attr-valid` | 1.3.1 | moderate |
| `form-control-label` | 1.3.1, 3.3.2, 4.1.2 | critical |
| `autocomplete-valid` | 1.3.5 | serious |
| `link-in-text-block` | 1.4.1 | minor, needs review |
| `meta-viewport` | 1.4.4 | critical |
| `meta-refresh` | 2.2.1 | critical |
| `blink`, `marquee` | 2.2.2 | serious |
| `bypass`, `skip-link-target` | 2.4.1 | serious, moderate |
| `page-title` | 2.4.2 | serious |
| `tabindex` | 2.4.3 | serious |
| `link-name`, `button-name`, `frame-title` | 2.4.4, 4.1.2 | serious, critical, serious |
| `empty-link` | 2.4.4 | minor |
| `focus-not-obscured` | 2.4.11 | moderate, needs review |
| `label-content-name-mismatch` | 2.5.3 | serious |
| `dragging-movements` | 2.5.7 | moderate, needs review |
| `target-size` | 2.5.8 | serious |
| `html-lang` | 3.1.1 | serious |
| `html-lang-valid` | 3.1.1, 3.1.2 | serious |
| `consistent-help` (site rule) | 3.2.6 | moderate |
| `redundant-entry` | 3.3.7 | minor, needs review |
| `accessible-authentication` | 3.3.8 | serious |
| `duplicate-id` | 4.1.2 | serious |
| `aria-valid-attr`, `aria-valid-attr-value`, `aria-required-attr` | 4.1.2 | critical |
| `aria-allowed-role` | 4.1.2 | minor |
| `aria-hidden-focusable` | 4.1.2 | serious |

A finding is either `Failed` or `NeedsReview`: a rule that HTML alone cannot decide reports a review for a person,
never a pass, so the gate fails on real barriers only. Only inline style is read, because the kit runs no CSS engine.

### WCAG 2.2 coverage

The table lists the 55 WCAG 2.2 A and AA success criteria with a reason for each; 4.1.1 is absent because WCAG 2.2
removed it. `checked` means a native rule decides the criterion from the HTML, `partly` means a rule tests part of it
or asks a person to confirm, and `manual` means no static check can decide it. `WcagCoverage.Rows` holds the table and
`WcagCoverage.ToMarkdown()` renders it; a test fails when the code, the README and `fixtures/a11y-audit/coverage.json`
differ.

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

The tool reads HTML. It never opens a browser, so every check that needs the rendered page reports a review for a
person: colour contrast, text resize, reflow, focus order and the focus ring, keyboard traps, pointer gestures, the
rendered target size, motion and the quality of alt text or captions. Media, live streams and real form submissions
need a person too.

The coverage table below marks those criteria `manual` or `partly`, and the report lists each needs-review item in its
last section, so a run never hides the work a person still has to do. Importing axe-core results adds the rendered
checks axe can make; it still does not replace a keyboard pass or a screen reader pass, and no automated check is a
compliance certification.

### Native rules vs axe

The 46 native page rules and the one site rule read the HTML this kit parses. They need no browser, they give the same
answer on every machine, and they cover what a parser can decide: a missing `alt`, a skipped heading level, an
unlabelled field, a bad `lang` value, a duplicate `id`, a broken `aria-*` reference and so on.

axe-core decides more, but it needs a browser. This kit does not bundle or wrap it. It reads the JSON that a run of
axe-core wrote on your machine and merges those findings into the same report, so one report carries both.

This tool does not include or modify axe-core. It can read the JSON that axe-core (MPL-2.0) writes when you run axe
yourself. Reading that JSON places no license duty on your code.

## CLI reference

`AnointedAutomation.A11yAudit.Cli` is the `anointed-a11y-audit` dotnet tool. It crawls, runs the same rules, merges
`--axe-results` files, writes a report and exits on the gate. Its package page has the run log and the worked output:
[AnointedAutomation.A11yAudit.Cli](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.A11yAudit.Cli/README.md).

```bash
dotnet tool install --global AnointedAutomation.A11yAudit.Cli
anointed-a11y-audit https://example.com/ --format html --output a11y-report.html
```

Usage: `anointed-a11y-audit <url> [--options]`.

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

| Exit code | Meaning |
|---|---|
| 0 | The run passes the gate, or the call asked for help, version or the rule list. |
| 1 | The run has more counted problems than `--fail-under` allows, or it read no page. |
| 2 | An argument or an input file was invalid. |

A run that read no page fails the gate, whatever `--fail-on` and `--fail-under` say, because a site the tool could not
reach is not a clean site. A call that cannot audit never exits 0, so a pipeline cannot read a typo as a pass.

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
ignores the baseline and counts every problem. `A11yBaseline` and `A11yGate` do the same from code.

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

The gate summary goes to stderr and the report to stdout, so redirecting the report keeps the file valid: `--format
sarif > a11y.sarif` writes nothing else into the file. Replace `example.com` with your own site.

## Report samples

`A11yReportRenderer.ToMarkdown` writes the plain-language report a content owner acts on. This excerpt is the report for
the fixture page `fixtures/a11y-audit/pages/church-home.html`:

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

## Page by page

### https://example.org/church-home

- This photo has no description.
  Where: <img src="logo.svg">
  Who it affects: A person using a screen reader hears only "image", so they miss what the photo shows.
  How to fix: In your page editor, click the photo, open its settings and type a short description in the Alt text box.
  For your developer: img-alt, WCAG 1.1.1 (A), html:nth-of-type(1) > body:nth-of-type(1) > header:nth-of-type(1) > img:nth-of-type(1)
```

## Release notes

The version and its notes are on the package page
([NuGet](https://www.nuget.org/packages/AnointedAutomation.A11yAudit)) and the repository tags
([releases](https://github.com/AnointedAutomation/AnointedAutomation/releases)). The two files that make a release new
are `A11yRule` rows in `RuleRegistry` and the rows of `WcagCoverage`.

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
- `GuardedFetcher.DefaultHandler(userAgent)` returns the transport the default fetcher reads through, so a caller can
  wrap it to count or log every request a run sends; the CLI counts them per host and writes them to its run log.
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
- A run that read no page fails the gate, whatever `failUnder` says, because a site the audit could not reach is not a
  clean site. `A11yGateResult.pagesRead` is the pages whose fetch did not fail, and `readNothing` is true when there are
  none.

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
