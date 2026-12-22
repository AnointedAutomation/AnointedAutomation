# AnointedAutomation.SEO

Jesus is King ✝️

Agent and search readiness for .NET, using AnointedAutomation.Logging, AnointedAutomation.Utility and AnointedAutomation.WebCrawling (every failure it handles is logged through it). Every checker reports through the same machine readable
result type (`SeoFinding` / `SeoReport`), so one report can carry sitemap, robots, llms, structured data and meta findings
together and be scored once.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.SEO`.

## What it covers

| Area | Types | Issue |
|---|---|---|
| XML sitemaps (images, video, news, hreflang, index splitting, agent resources) | `SitemapBuilder`, `SitemapUrl`, `SitemapImage`, `SitemapVideo`, `SitemapNews`, `SitemapAlternate`, `SitemapAgentResources`, `SitemapIndex` | #692 |
| IndexNow submissions and key files | `IndexNowClient`, `IndexNowResult`, `IndexNowEngineResult`, `IndexNowStatus`, `IndexNowKey` | #693 |
| schema.org JSON-LD (Product, Offer, AggregateRating, Organization, WebSite, BreadcrumbList, FAQPage, Article, LocalBusiness) | `JsonLdProduct`, `JsonLdOrganization`, `JsonLdWebSite`, `JsonLdBreadcrumbList`, `JsonLdFaqPage`, `JsonLdArticle`, `JsonLdLocalBusiness` | #694 |
| Meta and head tag checking | `MetaChecker`, `MetaHead` | #695 |
| Duplicate meta tags on one page (title, description, `og:*`, `twitter:card`) reported as `meta.*.multiple` | `MetaChecker`, `MetaHead` | #806 |
| Redirect maps and canonical URL rules | `RedirectTable`, `RedirectEngine`, `CanonicalUrl` | #696 |
| llms.txt, llms-full.txt and llms.json generation | `LlmsTxtBuilder`, `LlmsFullBuilder`, `LlmsJsonBuilder`, `SiteModel` | #697 |
| robots.txt policy with AI crawler presets and Content Signals | `RobotsPolicyBuilder`, `RobotsPolicy`, `CrawlerBots` | #698 |
| Markdown content negotiation | `MarkdownNegotiation`, `HtmlMarkdownConverter` | #699 |
| Agent product feeds (OpenAI's flat ChatGPT upload and Google Merchant/UCP) | `FeedProduct`, `AcpFeedBuilder`, `MerchantFeedBuilder`, `FeedValidator`, `FeedTarget` | #700 |
| HTTP Message Signatures verification (Web Bot Auth) | `AnointedAutomation.APIMiddlewares.BotDefense.WebBotAuth` | #701 |
| Scored audits tying them together | `SeoAudit` (a URL), `RepositoryAudit` (local code, no network) | #702 |
| Sitemap URL and canonical link integrity (status, redirects, redirect or canonical loops) | `SeoAudit` (`MaxUrls`, `Concurrency`, `CheckLinks`) | #819 |
| Discovery files in `/.well-known` (security.txt per RFC 9116, change-password per the W3C (provisional), api-catalog per RFC 9727) | `SecurityTxtBuilder`, `SecurityTxt`, `ChangePasswordRedirect`, `ApiCatalogBuilder`, `ApiCatalog`, `WellKnownPaths` | #803 |

## Results

```csharp
using AnointedAutomation.SEO;

var report = new SeoReport();
report.Add(new SeoFinding("meta.title.missing", SeoSeverity.Error, "The page has no <title>.", "/pricing"));

Console.WriteLine(report.Passed);   // false: one error
Console.WriteLine(report.Score);    // 75
```

Errors cost 25 points, warnings 8 and info 1, floored at 0, so a report never scores zero just by having many findings.
`SeoSeverity.None` exists for the enum convention and is rejected by `SeoFinding`, so a checker never reports an
undetermined severity.

## Sitemaps

```csharp
using AnointedAutomation.SEO.Sitemaps;

var sitemap = new SitemapBuilder();
sitemap.Add(new SitemapUrl("https://example.com/pricing")
{
    changeFrequency = ChangeFrequency.Monthly,
    priority = 0.8,
    lastModified = new DateTimeOffset(2026, 11, 30, 0, 0, 0, TimeSpan.Zero),
    Images = { new SitemapImage("https://example.com/og/pricing.png") { Title = "Pricing" } },
});

// Every enabled agent resource is listed automatically: llms.txt, llms-full.txt,
// llms.json, Markdown page versions, product feeds, the MCP URL and API docs.
var agents = new SitemapAgentResources("https://example.com");
agents.MarkdownPages.Add("/pricing");
agents.Feeds.Add("/openai.json");
agents.McpUrl = "https://example.com/mcp";
sitemap.AddAgentResources(agents);

SitemapSet set = sitemap.BuildSite(i => $"https://example.com/sitemap-{i + 1}.xml");
// set.Documents: the urlset documents (50,000 URL / 50 MB split)
// set.Index: the sitemapindex, or null for one document
```

The news extension is validated against its 1,000-URL and 48-hour limits, and a core document validates against the
sitemaps.org 0.9 XSD.

## robots.txt

```csharp
using AnointedAutomation.SEO.Robots;

RobotsPolicy policy = new RobotsPolicyBuilder()
    .PointAgentsTo("https://api.example.com/mcp") // optional comment: agents use the API or MCP server
    .SearchEnginesOnly()                          // the default policy
    .Sitemap("https://example.com/sitemap.xml")
    .Build();

Console.WriteLine(policy.ToText());
```

`SearchEnginesOnly()` is the default policy (owner decision on #698): it allows only search engines and blocks every AI
crawler, training and AI search alike. It writes one `Allow: /` group naming the search engines (Googlebot, Bingbot,
Applebot, YandexBot, Baiduspider), one `Disallow: /` group naming every AI crawler and fetcher (GPTBot, ClaudeBot,
Google-Extended, Applebot-Extended, CCBot, Bytespider, Meta-ExternalAgent, OAI-SearchBot, Claude-SearchBot,
PerplexityBot, ChatGPT-User, Claude-User, Perplexity-User), a `User-agent: *` group with `Disallow: /`, and
`Content-Signal: search=yes, ai-input=no, ai-train=no`. AI agents are pointed to the API or MCP server instead of
crawling; `PointAgentsTo` writes that as a comment because robots.txt has no standard directive for it.

`BlockTrainingBots()`, `AllowSearchAndCitationBots()` and `NoteUserTriggeredFetchers()` stay as opt-in presets for a
site that wants a different policy; none of them is the default.

The bot list (`CrawlerBots`: `SearchEngines`, `Ai`, `Training`, `Search`, `UserFetchers`) is built from the one crawler
catalog shared with AnointedAutomation.APIMiddlewares (`dotnet/AnointedAutomation.WebCrawling/CrawlerCatalog.cs`, compiled into AnointedAutomation.WebCrawling.dll), so the robots policy and APIMiddlewares' verified good crawlers come from one list. The JS kit
mirrors it and a parity test keeps the two equal. Content Signals follows the current draft vocabulary; IETF AIPREF
(https://ietf.org/blog/ai-pref-progress) is tracked for the standard `Content-Signal`/preference vocabulary as it is
finalized.

## llms.txt

```csharp
using AnointedAutomation.SEO.Llms;

var site = new SiteModel("Example", "Pricing, docs and the API reference for Example.")
    .AddSection("Docs", new SiteLink("https://example.com/docs", "Getting started with Example"));

Console.WriteLine(site.ToLlmsTxt());   // llms.txt (llmstxt.org)
Console.WriteLine(site.ToLlmsJson());  // llms.json
```

## Product feeds

`AcpFeedBuilder` emits OpenAI's flat ChatGPT product-upload feed, as JSONL or TSV, one row per variant: `item_id`,
`url`, `image_url`, `seller_name`, `price`, `target_countries` and the other canonical columns. This is the flat upload
format, not the nested ACP 2026-04-17 `Product` feed resource. `MerchantFeedBuilder` emits the RSS 2.0 Google
Merchant/UCP feed. `FeedValidator.Validate(products, FeedTarget.OpenAi)`, `FeedTarget.Merchant` or `FeedTarget.All`
checks the common offer fields and the extra brand, seller and country fields each target requires; both builders fail
closed on their own target's errors before rendering.

## Code audit

`RepositoryAudit` audits a repository's own code, with no network requests. It maps page and API routes from the
conventions of Next.js (App and Pages Router), SvelteKit, Astro, Nuxt, Remix, React Router/TanStack route config,
Vite HTML and static HTML, then checks the repository's
`robots.txt`, `sitemap.xml` (including a local sitemap index), `llms.txt`, `llms.json`, product feeds and every static
HTML page's meta and JSON-LD. It also reports routes the sitemap does not list.

```csharp
using AnointedAutomation.SEO.Audit;

RepositoryAuditResult result = RepositoryAudit.Check("/path/to/your/site");
foreach (PublicEndpoint endpoint in result.Endpoints)
{
    Console.WriteLine(endpoint.Kind + " " + endpoint.Path + " from " + endpoint.File);
}
Console.WriteLine(result.ToText());   // score, endpoints, findings and agent files
Console.WriteLine(result.ToJson());   // the same for CI
```

Dynamic routes (`/blog/:slug`) are listed but skipped by sitemap coverage, because the concrete URLs are unknown. Set
`RepositoryAuditOptions.BaseUrl` when the canonical and hreflang checks need a site origin.

## URL audit

For a deployed site, `SeoAudit` fetches the page and the conventional agent files over HTTP:

```csharp
using AnointedAutomation.SEO.Audit;

SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com");
Console.WriteLine(result.Report.Score);
Console.WriteLine(result.ToText());
```

An agent file that answers 200 with the site's HTML page (the usual catch-all route) is reported as
`audit.robots.soft-404`, `audit.sitemap.soft-404`, `audit.llms.soft-404` or `audit.llms-json.soft-404`; the page is not
parsed as robots, sitemap or llms content.

Every request is checked before it is sent: loopback, private, link-local, multicast and internal targets are refused
on the first URL and again on every redirect, and reported as `audit.fetch.blocked`. Host names are resolved and each
answer must be public, so one private answer blocks the request; the guard's reason is in the finding. The page is
read up to `MaxPageBytes` (400 KB), the sitemap up to `MaxSitemapBytes` (the 50 MB protocol limit) and each other agent
file or feed up to `MaxFileBytes` (4 MB); streaming stops at the limit instead of buffering the whole body, and a file
over its cap is reported as `audit.file.over_cap` (Warning, not validated) instead of invalid. A transport failure
(connection, timeout, I/O) is reported with its message: `audit.page.unreachable` for the page, `audit.fetch.failed`
for an agent file or feed, and in each resource's `Failure`.
Set `AllowPrivateHosts` to audit your own machine. A custom `Handler` must not follow redirects itself, because the
audit follows and re-checks each hop; the default handler does not.

### Link integrity

After the sitemap check the audit reads the `<loc>` URLs of the sitemap it already fetched (a `<sitemapindex>` is
followed for at most five child sitemaps), dedupes them in document order and checks the first `MaxUrls` (50 by
default). Every URL is fetched **once, without following its redirect**, so a 301 is visible:

- a `200` page's canonical is resolved and its target is fetched once, too;
- a `3xx` is reported and its `Location` is fetched once to look for a loop, and a redirect target that cannot be
  fetched is reported as `audit.sitemap-url.unreachable` naming the target;
- a `4xx`/`5xx` names the status; a transport failure or timeout names the reason.

`MaxUrls` 0 turns the step off, `CheckLinks = false` skips it, and `Concurrency` (1 to 16, default 4) bounds the
requests in flight. Findings are added in sitemap order, not completion order, and each URL is fetched at most once
per run. The private-host refusal, byte caps and `MaxRedirects` apply to every request of this step: a `<loc>` or
canonical on a private address is reported as `audit.fetch.blocked` and never requested, and a `<loc>` on another
host is reported and never requested. A child sitemap is never skipped silently: a refused child is
`audit.fetch.blocked`, a child that cannot be read (a failed request, a non-200 answer or a body over the cap) is
`sitemap.unreadable`, and malformed child XML is `sitemap.invalid`.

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

The 2026-12-09 trial of anointedautomation.net is the case this catches. `/services` answered `301` to `/services/`,
and the canonical on `/services/` pointed back at `/services`, so the kit reported one `audit.sitemap-url.redirect`
and one `audit.redirect-canonical-loop` for the pair instead of a clean sitemap URL:

```text
[Warning] audit.sitemap-url.redirect: The sitemap URL https://www.example.com/services answered 301 with a redirect to https://www.example.com/services/. (https://www.example.com/services)
[Error] audit.redirect-canonical-loop: The sitemap URL https://www.example.com/services redirects to https://www.example.com/services/, whose canonical points back to https://www.example.com/services. (https://www.example.com/services)
```

```csharp
SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com", new SeoAuditOptions
{
    MaxUrls = 100,     // 0 turns the step off
    Concurrency = 4,   // 1 to 16
    CheckLinks = true,
});
```

## Multi-page audit

`SeoAudit.CheckPagesAsync` (#820) audits the pages the sitemap lists, or an explicit list, with the same meta, head and
canonical checks as the single-page audit. The site-wide files are checked once, the pages are fetched under the host
guard and the byte caps, and the run returns one entry per page plus a summary:

```csharp
using AnointedAutomation.SEO.Audit;

SitePageAuditResult site = await SeoAudit.CheckPagesAsync(
    "https://example.com",
    options: null,
    new PageAuditOptions
    {
        Source = PageSource.Sitemap, // or PageSource.List with Urls set
        MaxPages = 25,               // 1 to 500, an error outside that range
        Concurrency = 4,             // 1 to 16
    });

Console.WriteLine(site.ToText());
string json = site.ToJson(); // url, score, findings, pages, summary
```

In list mode every URL must be on the same host as `siteUrl`; a URL on another host is not fetched and yields
`audit.page.foreign-host` (Warning). A non-200 page yields `audit.page.unreachable` (Error), a redirect that ends
elsewhere yields `audit.page.redirected` (Info) with the final URL, and a run over the cap adds `audit.pages.capped`
(Info). Duplicate titles and descriptions are reported once in `summary.crossPageFindings`, not once per page. The
summary also carries `pagesAudited`, `pagesSkippedByCap`, `pagesFailed`, `findingsBySeverity` (the page findings only),
`topFindingCodes` (at most 10), `worstPages` (at most 5), `pageScoreAverage` (rounded to 1 decimal) and `pageScoreMin`
(both null when no page was audited).

## Guarded fetching and crawl planning

The code the audit uses to fetch and to plan a crawl is public, in `AnointedAutomation.SEO.Crawling` (#850), so another
package reuses the one SSRF-guarded implementation instead of copying it. Nothing here changes what the audit reports.

```csharp
using AnointedAutomation.SEO.Crawling;

GuardedFetchOptions options = new GuardedFetchOptions(
    maxBytes: 400000,          // 1 or more; a longer body is cut and flagged
    maxRedirects: 5,           // 0 or more
    timeout: TimeSpan.FromSeconds(30),
    userAgent: "my-crawler/1.0");
// options.allowPrivateHosts = false, options.ResolveHost and options.Handler are optional.

using (GuardedFetcher fetcher = new GuardedFetcher(options))
{
    FetchAnswer page = await fetcher.GetAsync("https://example.com/", null, cancellationToken);
    FetchAnswer single = await fetcher.GetOnceAsync("https://example.com/old", cancellationToken);
    IReadOnlyList<FetchAnswer> many = await fetcher.GetManyAsync(urls, concurrency: 4, cancellationToken);
}

IReadOnlyList<string> sitemapUrls = SitemapUrlReader.ReadUrls(sitemapXml);
CrawlPlan plan = CrawlPlanner.Plan("https://example.com/", sitemapUrls, maxPages: 25);
```

The safeguards, in one place:

- The host guard runs on every hop, before the request: a literal loopback, private, link-local or documentation
  address is refused, a name is resolved and refused when any answer is private, and an unresolvable name is a refusal.
  `allowPrivateHosts` (off by default) opts back in.
- The default handler resolves once in its connect callback, refuses a non-public answer there and connects to the
  address it validated, so DNS rebinding cannot move a connection to a private target.
- A body is read only to `maxBytes`; one more byte is probed, so a cut body carries `truncated` and `bytesRead` instead
  of passing as complete.
- Redirects are followed one hop at a time and capped by `maxRedirects`; `GetOnceAsync` never follows one and returns
  its `Location`.
- `timeout` bounds one request.
- `GetManyAsync` keeps from 1 to 16 requests in flight and returns its answers in input order.
- Answers are cached per URL, Accept value and byte cap, so a page and its link check share one request and a small
  cap never hands its cut body to a caller that asked for more. A redirect hop or a failed request is not kept.
- A caller that cancels stops only its own wait: the shared request runs on no caller's token, so a concurrent or
  later caller that did not cancel still gets the answer. The timeout still bounds the request.
- `CrawlPlanner.Plan` keeps the same-origin URLs (scheme, host and port), each URL once, in input order, cut at
  `maxPages` with a hard ceiling of `HardPageCeiling` (500), and lists the foreign-origin URLs separately.
- A refused or failed request is a value (`FetchAnswer.blocked`, `Failure`), never an exception; only a bad option
  throws.

## Discovery files (`/.well-known`)

`WellKnownPaths` holds the three fixed paths and their content types. Each builder fails fast on input that breaks its
standard, and each `Validate` reports problems as `SeoFinding` codes, so a generator and an audit describe the same file
the same way. Only registered, standard-backed files are here; JSON comes from `System.Text.Json`, with no runtime
dependency.

```csharp
using AnointedAutomation.SEO.WellKnown;

// RFC 9116: at least one Contact and exactly one Expires.
SecurityTxt securityTxt = new SecurityTxtBuilder()
    .AddComment("Security policy")
    .AddContact("mailto:security@example.com")   // mailto, tel or https only
    .WithExpires(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero))
    .AddPolicy("https://example.com/security-policy")
    .WithPreferredLanguages("en", "fr-CA")
    .Build();
string file = securityTxt.ToText();                                  // LF line endings, one trailing LF
SeoReport check = securityTxt.Validate(DateTimeOffset.UtcNow);        // wellknown.security.*

// W3C "A Well-Known URL for Changing Passwords", provisional in the IANA registry: a temporary redirect.
ChangePasswordRedirect redirect = new ChangePasswordRedirect("/account/password", 302);
// redirect.Path is "/.well-known/change-password", redirect.Location "/account/password", redirect.statusCode 302

// RFC 9727: a Linkset document (RFC 9264 JSON form), one entry per API.
ApiCatalog catalog = new ApiCatalogBuilder()
    .AddApi("https://api.example.com", "https://api.example.com/openapi.json", "https://api.example.com/docs", null)
    .Build();
string linkset = catalog.ToJson();
```

Serving rules, from each standard:

| File | Path | Content type | Notes |
|---|---|---|---|
| security.txt | `WellKnownPaths.SecurityTxt` | `WellKnownPaths.SecurityTxtContentType` | https only; a copy at `/security.txt` is allowed (RFC 9116 section 3). Signing is not generated: sign the text of `ToText()`, or check a signed file with `SecurityTxt.Validate(text, now)` |
| change-password | `WellKnownPaths.ChangePassword` | none (a redirect) | provisional W3C registration; answer with 302, 303 or 307 and the `Location` of the real page |
| api-catalog | `WellKnownPaths.ApiCatalog` | `WellKnownPaths.ApiCatalogContentType` | over TLS; the content type carries the `profile` parameter RFC 9727 asks for, and a redirect to this path is allowed |

`Expires` is judged against a clock you pass in (`DateTimeOffset now`), never a hidden `DateTimeOffset.UtcNow`, and the
validator never throws on file content: it reports `wellknown.security.*`, `wellknown.change-password.*` and
`wellknown.api-catalog.*` codes with the severities listed in `SeoFinding.cs`.

## ASP.NET Core middleware

`AnointedAutomation.SEO.AspNetCore` wires the engines into ASP.NET Core (#696, #699):

```csharp
using AnointedAutomation.SEO.AspNetCore;

app.UseSeoRedirects(options =>
{
    options.Table = redirects;           // RedirectTable
    options.EnforceCanonical = true;     // trailing slash, case, tracking parameters
});
app.UseMarkdownNegotiation();            // Accept: text/markdown and .md URLs, with Vary: Accept
app.UseIndexNowKey(indexNowKey);         // serves /{key}.txt for IndexNow (#693)
```

`IndexNowClient.SubmitToEnginesAsync` submits to api.indexnow.org, Bing and Yandex in one call and returns one typed
`IndexNowEngineResult` per engine.

## Command line

`AnointedAutomation.SEO.Cli` is the `anointed-seo` dotnet tool (#702):

```bash
dotnet tool install --global AnointedAutomation.SEO.Cli
anointed-seo https://example.com --json --fail-under 80
```

Exit codes: `0` passed, `1` failed, `2` invalid arguments. The same audit ships as a JavaScript CLI in
`js/anointed-seo` (run `node cli.js https://example.com` from that folder; it is not on npm yet).

## License

MIT. See the repository's LICENSE. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.SEO
