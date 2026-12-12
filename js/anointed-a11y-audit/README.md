# @anointedautomation/anointed-a11y-audit

Jesus is King ✝️

A WCAG 2.2 AA site audit for Node 20+, with no runtime dependencies. The package holds one rule and finding model, one
rule registry and one dependency-free HTML parser, so every rule reports the same typed finding with the same WCAG
criterion, the same impact and the same element path. The numbers of `A11yLevel`, `A11yImpact`, `A11yStatus` and
`A11ySource` equal the .NET enums of `AnointedAutomation.A11yAudit`, so the two stacks name a finding the same way.

MIT licensed. This issue (#849) ships the model, the registry and the parser; rules, crawling, axe-core import, reports
and the command line follow in #850 to #858. The `anointed-a11y-audit` command is a stub that prints
`anointed-a11y-audit: not implemented yet (see #856)` and exits with code 2.

## Model

| Export | What it holds |
|---|---|
| `A11yRule` | A stable kebab-case id (`img-alt`), the WCAG 2.2 criteria it tests (`1.1.1`), the level (A or AA), the impact, plain-language help and the W3C Understanding page |
| `A11yFinding` | The rule id, status, impact, page URL, selector path, escaped HTML snippet of at most 200 characters, message, line, column and source |
| `ruleRegistry` | `pageRules`, `siteRules`, `find(id)` and `allRules()`; empty in 1.0.0 |
| `parseHtml` | The HTML parser: `parseHtml(html)` returns an `HtmlDocument` |

A normal audit outcome is a typed result, never a thrown error for a failed rule. An invalid argument throws a
`TypeError` naming the argument.

## HTML parser

`parseHtml(html)` builds the tree every rule reads, with the same rules as the .NET parser:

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

```js
import { parseHtml } from "@anointedautomation/anointed-a11y-audit";

const document = parseHtml("<img src=\"x\">");
const element = document.allElements.find((node) => node.tagName === "img");
console.log(element.path); // html > body > img:nth-of-type(1)
```

## License

MIT. See the repository's LICENSE. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/js/anointed-a11y-audit
