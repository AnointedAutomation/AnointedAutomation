# AnointedAutomation.SEO.AspNetCore

Jesus is King ✝️

ASP.NET Core middleware for the Anointed SEO kit: permanent redirects with canonical URL rules (#696) and Markdown
content negotiation for agents (#699). The zero-dependency engines live in `AnointedAutomation.SEO`; this package adds
the `IApplicationBuilder` registrations and the HTTP wiring.

MIT licensed. Targets net10.0 and needs the `Microsoft.AspNetCore.App` framework reference.
Installs with `dotnet add package AnointedAutomation.SEO.AspNetCore`.

## Redirects and canonical URLs

```csharp
using AnointedAutomation.SEO.AspNetCore;
using AnointedAutomation.SEO.Redirects;

var redirects = new RedirectTable()
    .Add("/old-pricing", "/pricing")                 // 301
    .Add("/docs/*", "/documentation/*", 308);        // permanent, method preserved

app.UseSeoRedirects(options =>
{
    options.Table = redirects;
    options.Origin = new Uri("https://example.com"); // absolute Location; null keeps it relative
    options.EnforceCanonical = true;                 // trailing slash, case, tracking parameters
    options.Canonical.lowercasePath = true;
});
```

GET and HEAD are redirected; other methods and a table loop continue down the pipeline. `Vary` is not touched here.
Register it before the endpoints that serve pages.

## Markdown for agents

```csharp
app.UseMarkdownNegotiation();
```

* `Accept: text/markdown` gets the page as clean Markdown when Markdown wins the q-value over `text/html`.
* `/pricing.md` is rewritten to `/pricing` and served as Markdown, so agents can use either form.
* The downstream HTML response is buffered and converted with `HtmlMarkdownConverter`: headings, links, lists, tables
  and JSON-LD facts stay; nav, header, footer, aside, forms and scripts go.
* Every HTML and Markdown answer carries `Vary: Accept`, so caches keep the two representations apart. It is added as
  the response starts, so a page streamed by the handler still has it on the wire.
* Non-HTML responses (JSON, XML, files) pass through untouched, and the response body is only rewritten for a 200
  `text/html` answer with no `Content-Encoding`. A body larger than `MaxBufferBytes` (validated at startup; 4 MB by
  default, `MarkdownNegotiationOptions.DefaultMaxBufferBytes`) streams through unchanged as HTML.

Register it before the endpoints that render pages; it needs to see their HTML response.

## License

MIT. See the repository's LICENSE. Source:
https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.SEO.AspNetCore
