# AnointedAutomation.SEO.Cli

Jesus is King ✝️

`anointed-seo` is the dotnet tool for the Anointed SEO kit (#702). Point it at a local repository to audit its own code
with no network requests, or at a URL to audit a deployed site. It uses the same checkers as `AnointedAutomation.SEO`.

MIT licensed. Targets net10.0.

```bash
dotnet tool install --global AnointedAutomation.SEO.Cli
anointed-seo ./path/to/your/site
anointed-seo https://example.com
```

## What it checks

**A directory** is scanned offline. The tool maps page and API routes from Next.js (App and Pages Router), SvelteKit,
Astro, Nuxt, Remix, React Router/TanStack route config, Vite HTML and static HTML conventions, then checks the
repository's `robots.txt` (AI crawler policy, sitemap
reference), `sitemap.xml` (including a local sitemap index), `llms.txt`, `llms.json`, the conventional agent feed files,
and each static HTML page's meta, head tags and JSON-LD. It reports endpoints the sitemap does not list and makes no
HTTP request.

**A URL** fetches the page and `/robots.txt`, `/sitemap.xml`, `/llms.txt`, `/llms.json`, the conventional feed paths and
a Markdown-negotiated response. Findings are scored in both modes: errors cost 25 points, warnings 8 and info 1.

## Usage

```text
anointed-seo <directory> [options]
anointed-seo <url> [options]

  --json               Print the machine readable report instead of readable text.
  --fail-under <n>     Exit 1 when the score is below n (0-100).
  --timeout <seconds>  Timeout for each request. URL audits only. Default 30.
  --max-urls <n>       Check at most n sitemap URLs for status, redirects and loops. 0 skips
                       the check. URL audits only. Default 50.
  --concurrency <n>    Link integrity and page requests in flight at once (1-16).
                       URL audits only. Default 4.
  --pages              Audit the pages listed in the site's sitemap. URL audits only.
  --page-url <url>     Audit this page (repeatable); switches to an explicit list.
                       URL audits only.
  --url-file <path>    Audit the URLs in a file, one per line; # comments and blank
                       lines are ignored. URL audits only.
  --max-pages <n>      Audit at most n pages (1-500). URL audits only. Default 25.
  --no-links           Skip the sitemap URL and canonical link check. URL audits only.
  --no-markdown        Skip the Markdown content negotiation check. URL audits only.
  --allow-private-hosts  Allow loopback and private network targets. URL audits only.
  --quiet              Print nothing; the exit code carries the answer.
  -h, --help           Show this help.
  --version            Show the tool version.
```

```bash
anointed-seo ./path/to/your/site --json --fail-under 80
anointed-seo https://example.com --json --fail-under 80
anointed-seo https://example.com --max-urls 100 --concurrency 8
```

### Link integrity

A URL audit also checks the sitemap's own URLs. Each `<loc>` is fetched once without following its redirect, and a
200 page's canonical is resolved and fetched once, so a redirect or a stale canonical is visible instead of being
followed silently. A `<loc>` on another host is reported and never requested, and findings keep sitemap order.

| Code | Severity | Message |
|---|---|---|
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
reports one `audit.sitemap-url.redirect` and one `audit.redirect-canonical-loop`, so a sitemap that looks complete but
wastes crawl is visible in the report:

```text
[Warning] audit.sitemap-url.redirect: The sitemap URL https://www.example.com/services answered 301 with a redirect to https://www.example.com/services/. (https://www.example.com/services)
[Error] audit.redirect-canonical-loop: The sitemap URL https://www.example.com/services redirects to https://www.example.com/services/, whose canonical points back to https://www.example.com/services. (https://www.example.com/services)
```

### Multi-page audit

`--pages` audits the sitemap's pages; `--page-url` (repeatable) or `--url-file` audits an explicit list. Giving
`--pages` together with `--page-url` or `--url-file` is a usage error (exit 2). Each page runs the full meta, head,
canonical and JSON-LD checks, the site-wide files are checked once, and the JSON report has `pages`, each with `url`,
`finalUrl`, `statusCode`, `redirectCount`, `score` and `findings`, plus a `summary`. `--fail-under` also applies to
`summary.pageScoreMin`, so one weak page fails the run. The page findings carry `audit.page.foreign-host` (Warning),
`audit.page.redirected` (Info) and `audit.pages.capped` (Info); a non-200 page is `audit.page.unreachable` (Error).

```bash
anointed-seo https://example.com --pages --max-pages 25 --json
anointed-seo https://example.com --page-url https://example.com/pricing --page-url https://example.com/docs
anointed-seo https://example.com --url-file pages.txt --fail-under 80
```

Exit codes: `0` the audit passed (no errors and the score met `--fail-under`), `1` the audit failed, `2` the arguments
were invalid.

```json
{
  "root": "/path/to/your/site",
  "passed": true,
  "score": 100,
  "errors": 0,
  "warnings": 0,
  "info": 0,
  "endpoints": [{ "path": "/pricing", "kind": "page", "file": "app/pricing/page.tsx", "framework": "next-app" }],
  "findings": [],
  "resources": [{ "path": "/robots.txt", "file": "public/robots.txt", "found": true }]
}
```

## License

MIT. See the repository's LICENSE. Source:
https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.SEO.Cli
