# AnointedAutomation.SEO.Cli

Jesus is King ✝️

`anointed-seo` is the dotnet tool for the Anointed SEO kit (#702): it audits one URL for agent and search readiness,
using the same checkers as `AnointedAutomation.SEO`.

MIT licensed. Targets net10.0.

```bash
dotnet tool install --global AnointedAutomation.SEO.Cli
anointed-seo https://example.com
```

## What it checks

The page's meta and head tags and its JSON-LD validity, then `/robots.txt` (AI crawler policy, sitemap reference),
`/sitemap.xml`, `/llms.txt`, `/llms.json`, the conventional agent feed paths (`/openai.json`, `/feed.json`,
`/products.jsonl`) and whether `Accept: text/markdown` is served with `Vary: Accept`. Findings are scored: errors cost
25 points, warnings 8 and info 1.

## Usage

```text
anointed-seo <url> [options]

  --json               Print the machine readable report instead of readable text.
  --fail-under <n>     Exit 1 when the score is below n (0-100).
  --timeout <seconds>  Timeout for each request. Default 30.
  --no-markdown        Skip the Markdown content negotiation check.
  --quiet              Print nothing; the exit code carries the answer.
  -h, --help           Show this help.
  --version            Show the tool version.
```

```bash
anointed-seo https://example.com --json --fail-under 80
```

Exit codes: `0` the audit passed (no errors and the score met `--fail-under`), `1` the audit failed, `2` the arguments
were invalid.

```json
{
  "url": "https://example.com/",
  "passed": true,
  "score": 100,
  "errors": 0,
  "warnings": 0,
  "info": 0,
  "findings": [],
  "resources": [{ "path": "/robots.txt", "status": 200, "contentType": "text/plain", "found": true }]
}
```

## License

MIT. See the repository's LICENSE. Source:
https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.SEO.Cli
