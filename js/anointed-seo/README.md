# @anointedautomation/anointed-seo

Jesus is King ✝️

Agent and search readiness for Node 20+, with no runtime dependencies. The gzip helpers use Node's `node:zlib`; every
other API is runtime-neutral. Every checker reports
through the same machine readable result (`SeoFinding` / `SeoReport`), so one report can carry sitemap, robots, llms,
structured data and meta findings together and be scored once.

MIT licensed. On npm: `npm install @anointedautomation/anointed-seo`.

## Coverage

| Area | Exports | Issue |
|---|---|---|
| XML sitemaps (images, video, news, hreflang, index splitting, agent resources) | `SitemapBuilder`, `SitemapUrl`, `SitemapImage`, `SitemapVideo`, `SitemapNews`, `SitemapAlternate`, `SitemapAgentResources` | #692 |
| IndexNow submissions and key files | `IndexNowClient`, `IndexNowResult`, `IndexNowStatus`, `INDEXNOW_ENGINES`, `createIndexNowKeyHandler`, `createIndexNowKeyWebHandler` | #693 |
| schema.org JSON-LD | `JsonLdProduct`, `JsonLdOrganization`, `JsonLdWebSite`, `JsonLdBreadcrumbList`, `JsonLdFaqPage`, `JsonLdArticle`, `JsonLdLocalBusiness` | #694 |
| Meta and head tag checking | `checkMeta`, `checkMetaPages`, `MetaHead` | #695 |
| Redirect maps and canonical rules | `RedirectTable`, `RedirectEngine`, `canonicalizeUrl` | #696 |
| llms.txt, llms-full.txt and llms.json | `LlmsTxtBuilder`, `SiteModel`, `SiteLink` | #697 |
| robots.txt policy with AI presets and Content Signals | `RobotsPolicyBuilder`, `CrawlerBots` | #698 |
| Markdown content negotiation | `handleMarkdown`, `acceptsMarkdown`, `createExpressHandler`, `createWebHandler` | #699 |
| Agent product feeds (OpenAI ACP and Google Merchant/UCP) | `toAcpJsonLines`, `toAcpTsv`, `toMerchantXml`, `validateFeed` | #700 |
| HTTP Message Signatures verification (Web Bot Auth) | `verifyWebBotAuth` | #701 |
| Scored audit tying them together | `auditSite` | #702 |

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

## Audit CLI

The package ships the `anointed-seo` command, built on `auditSite`:

```bash
npx @anointedautomation/anointed-seo https://example.com
npx @anointedautomation/anointed-seo https://example.com --json --fail-under 80
```

It checks the page's meta and JSON-LD, then `/robots.txt`, `/sitemap.xml`, `/llms.txt`, `/llms.json`, the conventional
agent feeds and Markdown negotiation, and prints the scored report as readable text or JSON. Exit codes: `0` passed,
`1` failed, `2` invalid arguments. `--no-markdown` skips the negotiation request, `--quiet` leaves the exit code to
carry the answer and `--timeout <seconds>` bounds each request (default 30).

## License

MIT. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/js/anointed-seo
