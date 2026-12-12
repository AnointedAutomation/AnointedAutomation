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
| `crawlPlanned(startUrl, options)` | Reads only the pages a sitemap or a list names, in order, with robots.txt and the page cap |
| `parseRobots(text, agentToken)` | Reads robots.txt per RFC 9309 and answers `isAllowed(path)` |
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

## Crawling

`auditSite(startUrl, options)` reads only the pages the owner asked for when the options name a source:

```js
import { auditSite } from "@anointedautomation/anointed-a11y-audit";

const site = await auditSite("https://example.com/", {
  sourceKind: "sitemap",
  sitemapUrl: "https://example.com/sitemap.xml",
  maxPages: 25,
});
```

| Option | Default | Range | What it does |
|---|---|---|---|
| `sourceKind` | — | `"sitemap"` or `"list"` | Where the page URLs come from |
| `sitemapUrl` | — | absolute http or https, same host | The sitemap the `sitemap` source reads |
| `urls` | — | one or more absolute URLs | The pages the `list` source reads, in order |
| `maxPages` | 25 | 1 to 500 | How many pages are read at most |
| `concurrency` | 4 | 1 to 16 | How many page requests are in flight at once |
| `respectRobots` | true | — | Keep out the paths robots.txt disallows |
| `delayBetweenRequestsMs` | 0 | 0 to 60000 | Wait between two requests; above 0 reads one page at a time |
| `maxPageBytes` | 2000000 | more than 0 | The byte cap of one page body |
| `maxRedirects` | 5 | 0 to 10 | How many redirects one page may take |
| `timeoutSeconds` | 20 | 1 to 120 | How long one read may take |
| `allowPrivateHosts` | false | — | Let the crawl read a loopback or private host |
| `userAgent` | `anointed-a11y-audit/1.0 (...)` | not blank | The agent the request sends and the robots.txt product token |
| `fetchImpl` | the real fetch | — | The transport a test replaces, so a crawl runs offline |
| `resolveHost` | null | — | Resolves a host before the read; a private address it returns refuses the page |

A value outside its range throws a `RangeError` naming the option; nothing is clamped. Without `sourceKind`, `auditSite`
keeps the link-following crawl of `crawlSite`. With `sourceKind`, it never follows a link, stays on the site host, reads
each exact URL once and returns the pages in plan order, so two runs give byte-identical JSON through `toJson(site)`.

The crawl reports what it did not read in `site.siteFindings`: `foreign-host`, `page.not-html`, `page.failed`,
`page.truncated`, `robots.disallowed` and `robots.unavailable`. robots.txt is read per RFC 9309: a 404 or 410 allows
everything, and a 5xx or an unreadable file skips every page. `site.topRules` names the ten rules with the most failed
findings and `site.worstPages` the ten pages with the most.

## Limits

The tool reads HTML only. Color contrast, focus order, keyboard traps, target size and content on hover need a browser
and a person. The tool finds many but not all WCAG failures; manual testing is still required, and the tool is not a
compliance certification.

## License

MIT. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/js/anointed-a11y-audit
