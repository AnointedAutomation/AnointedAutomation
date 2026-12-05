# AnointedAutomation.SEO

Jesus is King ✝️

Agent and search readiness for .NET, with no runtime dependencies. Every checker reports through the same machine readable
result type (`SeoFinding` / `SeoReport`), so one report can carry sitemap, robots, llms, structured data and meta findings
together and be scored once.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.SEO`.

## What it covers

| Area | Types | Issue |
|---|---|---|
| XML sitemaps (images, video, news, hreflang, index splitting) | `Sitemap`, `SitemapUrl`, `SitemapImage`, `SitemapVideo`, `SitemapNews`, `SitemapAlternate`, `SitemapIndex` | #692 |
| IndexNow submissions and key files | `IndexNowClient`, `IndexNowResult`, `IndexNowStatus` | #693 |
| schema.org JSON-LD (Product, Offer, AggregateRating, Organization, WebSite, BreadcrumbList, FAQPage, Article, LocalBusiness) | `JsonLdProduct`, `JsonLdOrganization`, `JsonLdWebSite`, `JsonLdBreadcrumbList`, `JsonLdFaqPage`, `JsonLdArticle`, `JsonLdLocalBusiness` | #694 |
| Meta and head tag checking | `MetaChecker`, `MetaHead` | #695 |
| Redirect maps and canonical URL rules | `RedirectTable`, `RedirectEngine`, `CanonicalUrl` | #696 |
| llms.txt, llms-full.txt and llms.json generation | `LlmsTxtBuilder`, `LlmsFullBuilder`, `LlmsJsonBuilder`, `SiteModel` | #697 |
| robots.txt policy with AI crawler presets and Content Signals | `RobotsPolicyBuilder`, `RobotsPolicy`, `CrawlerBots` | #698 |
| Markdown content negotiation | `MarkdownNegotiation`, `HtmlMarkdownConverter` | #699 |
| Agent product feeds (OpenAI ACP and Google Merchant/UCP) | `FeedProduct`, `AcpFeedBuilder`, `MerchantFeedBuilder`, `FeedValidator` | #700 |
| HTTP Message Signatures verification (Web Bot Auth) | `AnointedAutomation.APIMiddlewares.BotDefense.WebBotAuth` | #701 |
| Scored audit tying them together | `SeoAudit` | #702 |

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

var sitemap = new Sitemap();
sitemap.Add(new SitemapUrl("https://example.com/pricing")
{
    ChangeFrequency = SitemapChangeFrequency.Monthly,
    Priority = 0.8m,
    LastModified = new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc),
    Images = { new SitemapImage("https://example.com/og/pricing.png") { Title = "Pricing" } },
});

string xml = sitemap.ToXml();          // urlset, 50,000 URL and 50 MB split into a sitemap index
string href = sitemap.WriteTo(directory); // writes sitemap.xml (or sitemap-1.xml, ... plus sitemap-index.xml)
```

## robots.txt

```csharp
using AnointedAutomation.SEO.Robots;

var policy = new RobotsPolicyBuilder()
    .AllowSearchAndCitationBots()   // OAI-SearchBot, Claude-SearchBot, PerplexityBot
    .BlockTrainingBots()            // GPTBot, ClaudeBot, Google-Extended, CCBot
    .NoteUserTriggeredFetchers()    // ChatGPT-User
    .ContentSignals(search: true, aiInput: true, aiTrain: false)
    .Sitemap("https://example.com/sitemap.xml")
    .Build();

Console.WriteLine(policy.ToString());
```

The bot list (`CrawlerBots`) is the same one APIMiddlewares uses for crawler verification, not a copy.

## llms.txt

```csharp
using AnointedAutomation.SEO.Llms;

var site = new SiteModel("Example", "Pricing, docs and the API reference for Example.")
    .AddSection("Docs", new SiteLink("https://example.com/docs", "Getting started with Example"));

Console.WriteLine(site.ToLlmsTxt());   // llms.txt (llmstxt.org)
Console.WriteLine(site.ToLlmsJson());  // llms.json
```

## Audit

```csharp
using AnointedAutomation.SEO.Audit;

SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com", httpClient);
Console.WriteLine(result.Report.Score);
Console.WriteLine(result.ToText());
```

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
```

## Command line

`AnointedAutomation.SEO.Cli` is the `anointed-seo` dotnet tool (#702):

```bash
dotnet tool install --global AnointedAutomation.SEO.Cli
anointed-seo https://example.com --json --fail-under 80
```

Exit codes: `0` passed, `1` failed, `2` invalid arguments. On npm, `@anointedautomation/anointed-seo` ships the same
command (`npx @anointedautomation/anointed-seo https://example.com`).

## License

MIT. See the repository's LICENSE. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.SEO
