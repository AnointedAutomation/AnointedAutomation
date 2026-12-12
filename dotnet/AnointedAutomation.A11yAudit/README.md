# AnointedAutomation.A11yAudit

Jesus is King ✝️

A WCAG 2.2 AA site audit for .NET with no third-party runtime dependency. The kit holds one rule and finding model, one
rule registry and one dependency-free HTML parser, so every rule reports the same typed finding with the same WCAG
criterion, the same impact and the same element path.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.A11yAudit`.

1.0.0 ships the model, the registry, the engine, the parser and the plain-language report. Rules, crawling, axe-core
import and the command line follow in #850 to #858.

## Model

| Type | What it holds |
|---|---|
| `A11yRule` | A stable kebab-case id (`img-alt`), the WCAG 2.2 success criteria it tests (`1.1.1`), the level (A or AA), the impact (critical, serious, moderate, minor), plain-language help and the W3C Understanding page |
| `A11yFinding` | The rule id, status (failed or needs review), impact, page URL, selector path, escaped HTML snippet of at most 200 characters, message, source line and column, source (native, axe or both), and the element's own visible text and the text of the heading above it, which give the report its plain-language place |
| `A11yPageResult` | The page URL, final URL, status, content type, bytes read, truncation flag, failure reason and findings |
| `A11ySiteResult` | The site URL, page results, audited, capped, robots-skipped and failed counts, failures per impact, needs-review count and site findings |
| `PageContext` | The absolute page URL and whether the body was truncated at the byte cap |
| `IA11yRule` / `ISiteRule` | `Evaluate` over one parsed document, or over every page of a site |
| `RuleRegistry` | The one list of page and site rules, `Find(id)` and `AllRules()` |

A normal audit outcome is a typed result, never an exception: a failed rule is a finding, a failed page is a
`A11yPageResult` with `Failure` set. Invalid arguments throw `ArgumentException` naming the argument.

Finding order is document order (source line, then column), then rule id ordinal, so the same bytes always produce the
same report.

## Reports

`A11yReportBuilder.Build(site, generatedOn)` turns one `A11ySiteResult` into the report a church secretary or a
communications volunteer can act on, and `A11yReportRenderer` writes it three ways from that one model, so the HTML,
the Markdown and the text cannot disagree:

| Renderer | Output |
|---|---|
| `A11yReportRenderer.ToHtml` | A self-contained page: `lang="en"`, a skip link, `header`, one `main`, `footer`, `h1` then `h2` then `h3`, escaped text, dark text on white and underlined links (contrast above 4.5:1), no script, no image and no external resource |
| `A11yReportRenderer.ToMarkdown` | The same sections as Markdown headings and lists |
| `A11yReportRenderer.ToText` | The same sections as plain text, for a terminal or an email |

The report has these sections, in this order:

| Section | What it says |
|---|---|
| Verdict | One paragraph: how many problems make the site hard to use, how many are urgent, and how many items need a person |
| How much it matters | The failed count of each impact, in plain words: Urgent, Important, Should fix and Nice to fix |
| Fix these first | Up to five fixes, ranked by impact weight times the number of places, divided by how hard the fix is |
| Page by page | Per page: what is wrong, where it is (the element's own text, else the heading above it, else its HTML), who it affects, the fix in a CMS, then the rule id, the WCAG criterion and the selector for a developer |
| Pages with no problems | One line with the URLs of the pages that had no finding |
| What this tool cannot check | The needs-review items grouped by rule, the pages the crawl could not read or cut short, and the criteria that need a person or a browser |

`RulePlainText` holds the words of every native rule and crawler finding of this kit: what is wrong, who it affects,
how to fix it in a CMS, and how hard the fix is (`FixEase`). A rule with no row, such as an imported axe-core result,
falls back to the finding's own message and the line "Ask your developer about this one."

Reading level: every sentence targets about grade 8 on the Flesch-Kincaid scale
(`0.39 x words / sentences + 11.8 x syllables / words - 15.59`), and `ReadingLevelTests` keeps it there by scoring every
plain-language row and every fixed report sentence at 9.0 or below.

The report is deterministic: the only date is the `generatedOn` the caller passes, the order of every section is fixed,
and user text is escaped for HTML and for Markdown.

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
