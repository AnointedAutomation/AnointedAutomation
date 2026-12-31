# @anointedautomation/anointed-seo

Jesus is King ✝️

Agent and search readiness for Node 20+, with no runtime dependencies. The gzip helpers use Node's `node:zlib`; every
other API is runtime-neutral. Every checker reports
through the same machine readable result (`SeoFinding` / `SeoReport`), so one report can carry sitemap, robots, llms,
structured data and meta findings together and be scored once.

MIT licensed. Not published to npm yet (checked 2026-12-09): `npm install @anointedautomation/anointed-seo` and
`npx @anointedautomation/anointed-seo` answer E404, so clone the repository and run the kit from its folder, as
[Install](#install) shows.

## Deprecation notice

Support for Node.js 20 will be removed by 2027-03-31. Upgrade to Node.js 22 or newer before then.

## Install

The kit has no runtime dependencies, so Node 20+ runs a clone as it is:

```bash
git clone https://github.com/AnointedAutomation/AnointedAutomation.git
cd AnointedAutomation/js/anointed-seo
node cli.js --help
```

The library examples below import `@anointedautomation/anointed-seo`. From a clone that bare specifier is not
installed; import `./src/index.js` (or point your package manager at the cloned folder) until the package is
published.

## Coverage

| Area | Exports | Issue |
|---|---|---|
| XML sitemaps (images, video, news, hreflang, index splitting, agent resources) | `SitemapBuilder`, `SitemapUrl`, `SitemapImage`, `SitemapVideo`, `SitemapNews`, `SitemapAlternate`, `SitemapAgentResources` | #692 |
| IndexNow submissions and key files | `IndexNowClient`, `IndexNowResult`, `IndexNowStatus`, `INDEXNOW_ENGINES`, `createIndexNowKeyHandler`, `createIndexNowKeyWebHandler` | #693 |
| schema.org JSON-LD | `JsonLdProduct`, `JsonLdOrganization`, `JsonLdWebSite`, `JsonLdBreadcrumbList`, `JsonLdFaqPage`, `JsonLdArticle`, `JsonLdLocalBusiness` | #694 |
| Meta and head tag checking | `checkMeta`, `checkMetaPages`, `MetaHead` | #695 |
| Duplicate meta tags on one page (title, description, `og:*`, `twitter:card`) reported as `meta.*.multiple` | `MetaHead`, `checkMeta` | #806 |
| Redirect maps and canonical rules | `RedirectTable`, `RedirectEngine`, `canonicalizeUrl` | #696 |
| llms.txt, llms-full.txt and llms.json | `LlmsTxtBuilder`, `SiteModel`, `SiteLink` | #697 |
| robots.txt policy (default: search engines only, every AI crawler blocked) with opt-in AI presets and Content Signals | `RobotsPolicyBuilder`, `CrawlerBots` | #698 |
| Markdown content negotiation | `handleMarkdown`, `acceptsMarkdown`, `createExpressHandler`, `createWebHandler` | #699 |
| Agent product feeds (OpenAI's flat ChatGPT upload and Google Merchant/UCP) | `toAcpJsonLines`, `toAcpTsv`, `toMerchantXml`, `validateFeed`, `FeedTarget` | #700 |
| HTTP Message Signatures verification (Web Bot Auth) | `verifyWebBotAuth` | #701 |
| Scored audits tying them together | `auditSite` (a URL), `auditRepository` (local code, no network) | #702 |
| Discovery files in `/.well-known` (security.txt per RFC 9116, change-password per the W3C (provisional), api-catalog per RFC 9727) | `SecurityTxtBuilder`, `SecurityTxt`, `ChangePasswordRedirect`, `ApiCatalogBuilder`, `ApiCatalog`, `WellKnownPaths` | #803 |

## Results

```js
import { SeoSeverity, SeoFinding, SeoReport } from "@anointedautomation/anointed-seo";

const report = new SeoReport();
report.add(new SeoFinding("meta.title.missing", SeoSeverity.Error, "The page has no <title>.", "/pricing"));

console.log(report.passed); // false: one error
console.log(report.score);  // 75
```

Errors cost 25 points, warnings 8 and info 1, floored at 0. `SeoSeverity.None` exists for parity with the .NET package and
is rejected by `SeoFinding`, so a checker never reports an undetermined severity.

## robots.txt

```js
import { RobotsPolicyBuilder } from "@anointedautomation/anointed-seo";

const policy = new RobotsPolicyBuilder()
  .pointAgentsTo("https://api.example.com/mcp") // optional comment: agents use the API or MCP server
  .searchEnginesOnly()                          // the default policy
  .sitemap("https://example.com/sitemap.xml")
  .build();

console.log(policy.toText());
```

`searchEnginesOnly()` is the default policy (owner decision on #698): it allows only search engines (Googlebot, Bingbot,
Applebot, YandexBot, Baiduspider) and disallows every AI crawler, training and AI search alike (GPTBot, ClaudeBot,
Google-Extended, CCBot, OAI-SearchBot, Claude-SearchBot, PerplexityBot, ChatGPT-User and the rest of `CrawlerBots.Ai`),
adds `User-agent: *` with `Disallow: /`, and states `Content-Signal: search=yes, ai-input=no, ai-train=no`.
`blockTrainingBots()`, `allowSearchAndCitationBots()` and `noteUserTriggeredFetchers()` are opt-in presets only.
`CrawlerBots` holds the same entries as the .NET kit's shared crawler catalog (`dotnet/AnointedAutomation.WebCrawling/CrawlerCatalog.cs`, also
the source of APIMiddlewares' verified good crawlers); `test/crawler-catalog-parity.test.js` fails when they drift.

## Markdown for agents

`handleMarkdown` is framework neutral; adapters wrap it for Express and any fetch style runtime:

```js
import { createExpressHandler } from "@anointedautomation/anointed-seo";

app.use(createExpressHandler({ htmlFor: async (path) => renderPage(path) }));
```

A request that sends `Accept: text/markdown` (or asks for the `.md` URL) gets the clean Markdown version and
`Vary: Accept`.

## Sitemaps and agent resources

```js
import { SitemapAgentResources, SitemapBuilder } from "@anointedautomation/anointed-seo";

const sitemap = new SitemapBuilder();
const agents = new SitemapAgentResources("https://example.com");
agents.markdownPages.push("/pricing");
agents.feeds.push("/openai.json");
agents.mcpUrl = "https://example.com/mcp";
sitemap.addAgentResources(agents);

const set = sitemap.buildSite((i) => `https://example.com/sitemap-${i + 1}.xml`);
// set.documents, set.locations and set.index (null for one document)
```

Every enabled agent-facing resource is listed automatically: `llms.txt`, `llms-full.txt`, `llms.json`, Markdown page
versions, product feeds, and the MCP/API docs URLs. The news extension is validated against its 1,000-URL and 48-hour
limits.

## IndexNow

`INDEXNOW_ENGINES` holds api.indexnow.org, Bing and Yandex; `client.submitToEngines(urls)` notifies all three in one
call. Serve the key file with `createIndexNowKeyWebHandler` (fetch/Next) or `createIndexNowKeyHandler` (Express).

## Product feeds

`toAcpJsonLines` and `toAcpTsv` emit OpenAI's flat ChatGPT product-upload feed, one row per variant, with `item_id`,
`url`, `image_url`, `seller_name`, `price`, `target_countries` and the other canonical columns. This is the flat upload
format, not the nested ACP 2026-04-17 `Product` feed resource. `toMerchantXml` emits the RSS 2.0 Google Merchant/UCP
feed. `validateFeed(products, FeedTarget.OpenAi)`, `FeedTarget.Merchant` or `FeedTarget.All` checks the common offer
fields and the extra brand, seller and country fields each target requires; each renderer fails closed on its own
target's errors.

## Audit a repository

`auditRepository` scans a local repository's own code and makes no network requests. It maps page and API routes from
Next.js (App and Pages Router), SvelteKit, Astro, Nuxt, Remix, React Router/TanStack route config, Vite HTML and
static HTML conventions, then checks the repository's
`robots.txt`, `sitemap.xml` (including a local sitemap index), `llms.txt`, `llms.json`, product feeds and every static
HTML page's meta and JSON-LD. Routes the sitemap does not list are reported.

```js
import { auditRepository } from "@anointedautomation/anointed-seo";

const result = auditRepository("/path/to/your/site");
for (const endpoint of result.endpoints) {
  console.log(endpoint.kind, endpoint.path, "from", endpoint.file);
}
console.log(result.toText()); // score, endpoints, findings and agent files
console.log(result.toJson()); // the same for CI
```

Dynamic routes (`/blog/:slug`) are listed but skipped by sitemap coverage. Pass `baseUrl` when canonical and hreflang
checks need a site origin.

## Audit CLI

From the cloned package folder (`cd js/anointed-seo`), `node cli.js` is the `anointed-seo` audit command. Point it at
a local repository for an offline code audit, or at a URL for a deployed site:

```bash
node cli.js ./path/to/your/site
node cli.js https://example.com
node cli.js ./path/to/your/site --json --fail-under 80
```

The CLI has one command, the audit: there are no separate `meta`, `llms.txt` or `sitemap` commands. `checkMeta`,
`LlmsTxtBuilder` and `SitemapBuilder` are library APIs only, called from your own code.

A directory is scanned offline: routes, `robots.txt`, `sitemap.xml`, `llms.txt`, `llms.json`, feeds and static HTML are
checked. A URL checks the page's meta and JSON-LD, then `/robots.txt`, `/sitemap.xml`, `/llms.txt`, `/llms.json`, the
conventional agent feeds and Markdown negotiation. An agent file that answers 200 with the site's HTML page (the usual
catch-all route) is reported as `audit.<file>.soft-404` and is not parsed. Every target is checked before it is
requested, including each redirect: loopback, private, link-local, multicast and internal addresses are refused and
reported as `audit.fetch.blocked`, while a host that does not resolve ends the audit with one
`audit.page.unreachable` finding naming the DNS failure instead of repeating it for every file. Bodies are read only
up to the limits (`maxPageBytes`, 400 KB; `maxFileBytes`, 4 MB), so an oversized answer is never buffered whole.
`auditSite` takes `allowPrivateHosts` to audit a local site and `maxRedirects` (5) to bound a redirect chain.

After the sitemap check the audit reads the sitemap's own `<loc>` URLs (a sitemap index is followed for at most five
child sitemaps), dedupes them in document order and checks the first `maxUrls` (50). Each URL is fetched once without
following its redirect, and a 200 page's canonical is resolved and fetched once, so a 301 or a stale canonical is
visible; a redirect target that cannot be fetched is reported as `audit.sitemap-url.unreachable` naming the target.
`maxUrls` 0 turns the step off, `checkLinks: false` skips it and `concurrency` (1 to 16, default 4) bounds the
requests in flight. Findings keep sitemap order, each URL is fetched at most once per run, and a `<loc>` or canonical
on a private address is reported as `audit.fetch.blocked` and never requested. A child sitemap is never skipped
silently: a refused child is `audit.fetch.blocked`, a child that cannot be read (a failed request, a non-200 answer or
a body over the cap) is `sitemap.unreadable`, and malformed child XML is `sitemap.invalid`.

| Code | Severity | Message |
|---|---|---|
| `sitemap.unreadable` | Error | `The child sitemap {url} of the sitemap index could not be read: {reason}` |
| `audit.sitemap-url.foreign-host` | Warning | `The sitemap URL {url} is on another host, so the audit did not fetch it.` |
| `audit.sitemap-url.redirect` | Warning | `The sitemap URL {url} answered {status} with a redirect to {location}.` |
| `audit.sitemap-url.status` | Error | `The sitemap URL {url} answered {status}.` |
| `audit.sitemap-url.unreachable` | Error | `The sitemap URL {url} could not be fetched: {reason}` |
| `audit.canonical.status` | Error | `The canonical target {target} of {page} answered {status}.` |
| `audit.canonical.redirect` | Warning | `The canonical target {target} of {page} answered {status} with a redirect.` |
| `audit.redirect-canonical-loop` | Error | `The sitemap URL {url} redirects to {location}, whose canonical points back to {url}.` |
| `audit.canonical.loop` | Error | `The canonical targets {first} and {second} point at each other.` |
| `audit.links.capped` | Info | `Checked {checked} of {total} sitemap URLs; {skipped} were skipped because maxUrls is {max}.` |

The `/services` case: `/services` answers `301` to `/services/`, whose canonical points back at `/services`. The run
reports one `audit.sitemap-url.redirect` and one `audit.redirect-canonical-loop` for the pair:

```text
[Warning] audit.sitemap-url.redirect: The sitemap URL https://www.example.com/services answered 301 with a redirect to https://www.example.com/services/. (https://www.example.com/services)
[Error] audit.redirect-canonical-loop: The sitemap URL https://www.example.com/services redirects to https://www.example.com/services/, whose canonical points back to https://www.example.com/services. (https://www.example.com/services)
```

```js
import { auditSite } from "@anointedautomation/anointed-seo";

const result = await auditSite("https://example.com", {
  maxUrls: 100, // 0 turns the step off
  concurrency: 4, // 1 to 16
  checkLinks: true,
});
```

### Multi-page audit

`auditPages` (#820) audits the sitemap's pages, or an explicit list, with the same meta, head and canonical checks. The
site-wide files are checked once, pages are fetched under the host guard and the byte caps (`pages.concurrency` bounds
the requests), and the result carries one entry per page plus a summary:

```js
import { auditPages } from "@anointedautomation/anointed-seo";

const site = await auditPages("https://example.com", {
  pages: {
    source: "sitemap", // or "list" with urls
    maxPages: 25,      // 1 to 500, an error outside that range
    concurrency: 4,    // 1 to 16
  },
});

console.log(site.toText());
const json = site.toJson(); // url, score, findings, pages, summary
```

In list mode every URL must be on the same host as the site; another host is not fetched and yields
`audit.page.foreign-host` (Warning). A non-200 page yields `audit.page.unreachable` (Error), a redirect that ends
elsewhere yields `audit.page.redirected` (Info) with `finalUrl`, and a run over the cap adds `audit.pages.capped`
(Info). Duplicate titles and descriptions appear once in `summary.crossPageFindings`. The summary also carries
`pagesAudited`, `pagesSkippedByCap`, `pagesFailed`, `findingsBySeverity` (the page findings only), `topFindingCodes`
(at most 10), `worstPages` (at most 5), `pageScoreAverage` (rounded to 1 decimal) and `pageScoreMin` (both null when
no page was audited). The CLI flags are `--pages`, `--page-url <url>`, `--url-file <path>` and `--max-pages <n>`;
`--pages` together with `--page-url` or `--url-file` is a usage error (exit 2).

Both print the scored report as readable text or JSON. Exit codes:
`0` passed, `1` failed, `2` invalid arguments. `--no-markdown` skips the negotiation request, `--quiet` leaves the exit
code to carry the answer and `--timeout <seconds>` bounds each request (default 30); `--no-markdown`, `--timeout`, `--max-urls <n>`, `--concurrency <n>` and `--no-links`
apply to URL audits only. `--allow-private-hosts` opts a loopback or private target back in for URL audits, since it is
refused by default.

Every URL request identifies the tool with an honest User-Agent,
`anointed-seo/<version> (+https://github.com/AnointedAutomation/AnointedAutomation)`, because a WAF in front of a site
(Cloudflare, Shopify) answers a request with no User-Agent with 403 and the audit would fail on every resource.
`--user-agent <value>` replaces it for one run, for a site whose allowlist names a different agent:

```bash
node cli.js https://example.com --user-agent "anointed-seo-trial/1.0"
```

## Discovery files (`/.well-known`)

`WellKnownPaths` holds the three fixed paths and their content types. Each builder fails fast on input that breaks its
standard, and each `validate` reports problems as `SeoFinding` codes, so a generator and an audit describe the same file
the same way. Only registered, standard-backed files are here; JSON comes from `JSON.stringify`, with no runtime
dependency.

```js
import {
  ApiCatalogBuilder, ChangePasswordRedirect, SecurityTxtBuilder, WellKnownPaths,
} from "@anointedautomation/anointed-seo";

// RFC 9116: at least one Contact and exactly one Expires.
const securityTxt = new SecurityTxtBuilder()
  .addComment("Security policy")
  .addContact("mailto:security@example.com")   // mailto, tel or https only
  .withExpires(new Date("2027-01-01T00:00:00Z"))
  .addPolicy("https://example.com/security-policy")
  .withPreferredLanguages("en", "fr-CA")
  .build();
const file = securityTxt.toText();                 // LF line endings, one trailing LF
const check = securityTxt.validate(new Date());    // wellknown.security.*

// W3C "A Well-Known URL for Changing Passwords", provisional in the IANA registry: a temporary redirect.
const redirect = new ChangePasswordRedirect("/account/password", 302);
// redirect.path is "/.well-known/change-password", redirect.location "/account/password", redirect.statusCode 302

// RFC 9727: a Linkset document (RFC 9264 JSON form), one entry per API.
const catalog = new ApiCatalogBuilder()
  .addApi("https://api.example.com", "https://api.example.com/openapi.json", "https://api.example.com/docs")
  .build();
const linkset = catalog.toJson();
```

Serving rules, from each standard:

| File | Path | Content type | Notes |
|---|---|---|---|
| security.txt | `WellKnownPaths.securityTxt` | `WellKnownPaths.securityTxtContentType` | https only; a copy at `/security.txt` is allowed (RFC 9116 section 3). Signing is not generated: sign the text of `toText()`, or check a signed file with `SecurityTxt.validate(text, now)` |
| change-password | `WellKnownPaths.changePassword` | none (a redirect) | provisional W3C registration; answer with 302, 303 or 307 and the `Location` of the real page |
| api-catalog | `WellKnownPaths.apiCatalog` | `WellKnownPaths.apiCatalogContentType` | over TLS; the content type carries the `profile` parameter RFC 9727 asks for, and a redirect to this path is allowed |

`Expires` is judged against a clock you pass in (`now: Date`), never a hidden `new Date()`, and `validate` never throws on
file content: it reports `wellknown.security.*`, `wellknown.change-password.*` and `wellknown.api-catalog.*` codes with the
same severities as the .NET kit.

## Guarded fetching and crawl planning

The code the audit uses to fetch and to plan a crawl is public (#850), so another package reuses the one SSRF-guarded
implementation instead of copying it. Nothing here changes what the audit reports.

```js
import { createGuardedFetcher, planCrawl, readSitemapUrls } from "@anointedautomation/anointed-seo";

const fetcher = createGuardedFetcher({
  maxBytes: 400_000,      // whole number, 1 or more
  maxRedirects: 5,        // whole number, 0 or more
  timeoutMs: 30_000,      // whole number, 1 or more
  allowPrivateHosts: false,
  userAgent: "my-crawler/1.0",
  resolveHost: async (host) => ["93.184.216.34"],
  fetchImpl: fetch,
});

const page = await fetcher.get("https://example.com/");
const single = await fetcher.getOnce("https://example.com/old");
const many = await fetcher.getMany(urls, 4);

const urls = readSitemapUrls(sitemapXml);
const plan = planCrawl("https://example.com/", urls, 25);
```

Every option is required: a missing one throws a `TypeError` that names it, and a bad number throws a `RangeError`. The
safeguards, in one place:

- The host guard runs on every hop, before the request: a literal loopback, private, link-local or documentation
  address is refused, a name is resolved and refused when any answer is private, and an unresolvable name is a refusal.
  `allowPrivateHosts` (off by default) opts back in.
- The default transport resolves through the socket's own lookup and connects only to an address it validated, so DNS
  rebinding cannot move a connection to a private target.
- A body is read only to `maxBytes`; one more byte is probed, so a cut body carries `truncated` instead of passing as
  complete.
- Redirects are followed one hop at a time and capped by `maxRedirects`; `getOnce` never follows one and returns its
  `location`.
- `timeoutMs` bounds one request.
- `getMany` keeps from 1 to 16 requests in flight and returns its answers in input order.
- Single-hop answers are cached per URL, Accept value and byte cap, so a page and its link check share one request
  and a small cap never hands its cut body to a caller that asked for more. A redirect hop or a failed request is not
  cached, so a self-redirect still counts real requests and a retry gets a real attempt.
- `planCrawl` keeps the same-origin URLs (scheme, host and port), each URL once, in input order, cut at `maxPages` with
  a hard ceiling of `HARD_PAGE_CEILING` (500), and lists the foreign-origin URLs separately.
- A refused or failed request is a value (`blocked`, `error`), never an exception; only a bad option throws.

## License

MIT. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/js/anointed-seo
