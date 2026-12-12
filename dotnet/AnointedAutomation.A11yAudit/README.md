# AnointedAutomation.A11yAudit

Jesus is King ✝️

A WCAG 2.2 AA site audit for .NET with no third-party runtime dependency. The kit holds one rule and finding model, one
rule registry and one dependency-free HTML parser, so every rule reports the same typed finding with the same WCAG
criterion, the same impact and the same element path.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.A11yAudit`.

This issue (#849) ships the model, the registry, the engine and the parser. Rules, crawling, axe-core import, reports and
the command line follow in #850 to #858.

## Model

| Type | What it holds |
|---|---|
| `A11yRule` | A stable kebab-case id (`img-alt`), the WCAG 2.2 success criteria it tests (`1.1.1`), the level (A or AA), the impact (critical, serious, moderate, minor), plain-language help and the W3C Understanding page |
| `A11yFinding` | The rule id, status (failed or needs review), impact, page URL, selector path, escaped HTML snippet of at most 200 characters, message, source line and column, and source (native, axe or both) |
| `A11yPageResult` | The page URL, final URL, status, content type, bytes read, truncation flag, failure reason and findings |
| `A11ySiteResult` | The site URL, page results, audited, capped, robots-skipped and failed counts, failures per impact, needs-review count and site findings |
| `PageContext` | The absolute page URL and whether the body was truncated at the byte cap |
| `IA11yRule` / `ISiteRule` | `Evaluate` over one parsed document, or over every page of a site |
| `RuleRegistry` | The one list of page and site rules, `Find(id)` and `AllRules()` |

A normal audit outcome is a typed result, never an exception: a failed rule is a finding, a failed page is a
`A11yPageResult` with `Failure` set. Invalid arguments throw `ArgumentException` naming the argument.

Finding order is document order (source line, then column), then rule id ordinal, so the same bytes always produce the
same report.

## HTML parser

`HtmlDocument.Parse(html)` builds the tree every rule reads. The parser is internal to the package, tolerant of invalid
markup and needs no package.

- Tag and attribute names are case-insensitive and stored lower case; the start tag's line and column are 1-based.
- Attribute values may be double-quoted, single-quoted or unquoted; a valueless attribute is an empty string; the first
  of two attributes with the same name wins.
- Void elements (`area`, `base`, `br`, `col`, `embed`, `hr`, `img`, `input`, `link`, `meta`, `source`, `track`, `wbr`)
  never take children; `/>` closes any element.
- An end tag closes the nearest open element of that name and every element opened after it; an unmatched end tag is
  ignored; unclosed elements close at the end of the input.
- A block start tag (`address`, `article`, `aside`, `blockquote`, `div`, `dl`, `fieldset`, `footer`, `form`, `h1` to
  `h6`, `header`, `hr`, `main`, `nav`, `ol`, `p`, `pre`, `section`, `table`, `ul`) closes an open paragraph.
- `li`, `option`, `tr`, `td`, `th`, `dt` and `dd` close an open sibling of their group.
- Comments, doctypes and processing instructions are skipped; `script` and `style` keep their element and lose their
  content; a `template` and its whole subtree are dropped; `noscript` content is parsed as normal HTML.
- Inside `svg` and `math` attribute names keep their source case (`viewBox`).
- `&amp;`, `&lt;`, `&gt;`, `&quot;`, `&apos;`, `&nbsp;`, `&copy;`, `&#n;` and `&#xh;` decode; any other named entity is
  kept literally.
- A missing `html`, `head` or `body` is synthesized, so the root is always an `html` element.

## Example

```csharp
using AnointedAutomation.A11yAudit;

PageContext page = new PageContext("https://example.com/", false);
IReadOnlyList<A11yFinding> findings = A11yEngine.EvaluatePage(html, page);
```

`RuleRegistry` is empty in 1.0.0, so the engine returns no findings until a rule issue registers a rule.

## License

MIT. See the repository's LICENSE. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.A11yAudit
