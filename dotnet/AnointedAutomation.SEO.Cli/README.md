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
  --no-markdown        Skip the Markdown content negotiation check. URL audits only.
  --allow-private-hosts  Allow loopback and private network targets. URL audits only.
  --quiet              Print nothing; the exit code carries the answer.
  -h, --help           Show this help.
  --version            Show the tool version.
```

```bash
anointed-seo ./path/to/your/site --json --fail-under 80
anointed-seo https://example.com --json --fail-under 80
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
