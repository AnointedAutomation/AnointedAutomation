# AnointedAutomation.SEO

Jesus is King ✝️

Agent and search readiness for .NET, with no runtime dependencies. Every checker reports through the same machine readable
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
catalog shared with AnointedAutomation.APIMiddlewares (`dotnet/Shared/CrawlerCatalog.cs`, compiled into both packages as
a linked source file), so the robots policy and APIMiddlewares' verified good crawlers come from one list. The JS kit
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
