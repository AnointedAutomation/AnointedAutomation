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
| `A11ySiteResult` | The site URL, page results, audited and failed counts, pages the cap and robots.txt kept out, failures per impact, needs-review count, site findings, `TopRules`, `WorstPages` and `ToJson()` |
| `A11ySiteAuditor` | `RunAsync` crawls, runs the rules, merges imported axe findings and returns one result |
| `A11yCrawler` | `RunAsync` reads only the pages a sitemap or a list names, obeys robots.txt and runs the rules on each |
| `RuleRegistry` | The one list of page and site rules, `Find(id)` and `AllRules()` |

A normal audit outcome is a typed result, never an exception: a failed rule is a finding, a failed page is an
`A11yPageResult` with `Failure` set. Invalid arguments throw `ArgumentException` naming the argument. Finding order is
source line, then column, then rule id ordinal, so the same bytes always give the same report.

## Crawler

`A11yCrawler.RunAsync(options, cancellationToken)` collects only the pages the site owner asked for, from a sitemap or an
explicit list, reads each one through `GuardedFetcher`, runs the page rules on every HTML page, runs the site rules over
the pages and returns one `A11ySiteResult` in plan order. It never follows a link in a page body, so two runs over one
site read the same pages in the same order and give byte-identical JSON (`A11ySiteResult.ToJson()`).

```csharp
using AnointedAutomation.A11yAudit;
using AnointedAutomation.A11yAudit.Crawl;

A11yCrawlOptions options = new A11yCrawlOptions();
options.SiteUrl = "https://example.com/";
options.sourceKind = A11ySourceKind.Sitemap;
options.SitemapUrl = "https://example.com/sitemap.xml";
options.maxPages = 25;

A11ySiteResult site = await A11yCrawler.RunAsync(options, CancellationToken.None);
```

| Option | Default | Range | What it does |
|---|---|---|---|
| `SiteUrl` | — | absolute http or https | The site the crawl stays on |
| `sourceKind` | — | `Sitemap` or `UrlList` | Where the page URLs come from; `None` is refused |
| `SitemapUrl` | — | absolute http or https, same host | The sitemap `Sitemap` mode reads |
| `Urls` | — | one or more absolute URLs | The pages `UrlList` mode reads, in order |
| `maxPages` | 25 | 1 to 500 | How many pages are read at most |
| `concurrency` | 4 | 1 to 16 | How many page requests are in flight at once |
| `respectRobots` | true | — | Keep out the paths robots.txt disallows |
| `delayBetweenRequestsMs` | 0 | 0 to 60000 | Wait between two requests; above 0 reads one page at a time and ignores `concurrency` |
| `maxPageBytes` | 2000000 | more than 0 | The byte cap of one page body |
| `maxRedirects` | 5 | 0 to 10 | How many redirects one page may take |
| `timeoutSeconds` | 20 | 1 to 120 | How long one read may take |
| `allowPrivateHosts` | false | — | Let the crawl read a loopback or private host |
| `UserAgent` | `anointed-a11y-audit/1.0 (...)` | not blank | The agent the request sends and the robots.txt product token |
| `Handler` | null | — | The transport a test replaces, so a crawl runs offline |
| `ResolveHost` | null | — | Resolves a host before the read; a private address it returns refuses the page |

A value outside its range throws `ArgumentOutOfRangeException` naming the option and a missing or wrong value throws
`ArgumentException`; nothing is clamped. Every page goes only through `GuardedFetcher`, so the crawl adds no HTTP code
of its own.

The crawl reports what it did not read, in `A11ySiteResult.SiteFindings`:

| Finding | Status | Impact | Why |
|---|---|---|---|
| `foreign-host` | NeedsReview | Minor | The URL is on another host, so it was never requested |
| `page.not-html` | NeedsReview | Minor | The content type is not `text/html` or `application/xhtml+xml`, so no rule read it |
| `page.failed` | Failed | Serious | The page answered 400 or more, or the request failed or was blocked |
| `page.truncated` | NeedsReview | Moderate | The body was cut at `maxPageBytes`, so problems past the cut are unknown |
| `robots.disallowed` | NeedsReview | Minor | robots.txt keeps the page out of the crawl |
| `robots.unavailable` | NeedsReview | Serious | robots.txt answered 5xx or could not be read, so no page was read (RFC 9309) |

robots.txt is fetched once per run from `<origin>/robots.txt` and matched per RFC 9309: the group of the most specific
product token, the longest path match and an `Allow` that wins a tie, with `*` and `$` supported. A 404 or 410 allows
everything; a 5xx, a blocked host or a failed read skips every page, because RFC 9309 treats an unreachable robots.txt
as a full disallow.

The summary also carries `TopRules` (ten rules with the most failed findings) and `WorstPages` (ten pages with the most),
both ordered, so a dashboard does not recompute them differently.

`SiteCrawler` and `A11ySiteAuditor` remain for a crawl that starts at one page and then follows the same-host links of
every page it reads, breadth first, plus the same-host pages of `/sitemap.xml`.

- `GuardedFetcher` refuses a loopback or private host on every hop, follows at most one redirect (same host only), caps
  the body at 2 MB, times out after 10 seconds and returns a typed failure instead of an exception.
- The page cap is 1 to 500 (`CrawlOptions.MaxPageCeiling`) and the default is 50.
- Two spellings of one page fetch once: the fragment is dropped, the host is lower case and a default port is removed.

## axe-core import

The kit does not bundle or wrap axe-core. `AxeReportImporter.Import(json, pageUrl)` reads the JSON that the user's own
axe run wrote and turns each violation node into a finding, and `Merge` turns a problem both stacks report on one
element into one finding with source `Both`. Reading axe's JSON output imposes no MPL-2.0 obligation on this MIT code;
axe-core itself is MPL-2.0 (file-level copyleft), which is fine to use unmodified.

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
