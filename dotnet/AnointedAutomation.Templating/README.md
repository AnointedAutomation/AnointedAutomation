# AnointedAutomation.Templating

Jesus is King ✝️

Parse a small `{{ }}` template syntax with dotted variable paths, escaped delimiters and nested if/else blocks into an immutable, thread-safe template. This release (1.0.0) covers parsing and rendering: options, the syntax tree, syntax errors, and rendering against dictionaries with `Template.Render`, `RenderResult` and `TemplateRenderException`.

## Installation

```bash
dotnet add package AnointedAutomation.Templating
```

- Target framework: `net10.0`
- Dependencies: none

## Quick start

```csharp
using AnointedAutomation.Templating;

TemplateOptions options = new TemplateOptions(maxNestingDepth: 4, strict: true, outputMode: TemplateOutputMode.Html);
Template template = TemplateParser.Parse(
    "Hello {{ user.name }}!{{#if user.active}} Welcome back.{{else}} Please confirm your email.{{/if}}",
    options);

Dictionary<string, object?> values = new Dictionary<string, object?>
{
    ["user"] = new Dictionary<string, object?>
    {
        ["name"] = "Ann",
        ["active"] = true
    }
};

RenderResult result = template.Render(values);
Console.WriteLine(result.Output);
```

## Rendering

`Template.Render` walks the parsed tree against `IReadOnlyDictionary<string, object?>` values. A path walks nested read-only dictionaries only; there is no reflection over objects. Substituted text is data and is never parsed again.

| Value | Output |
|---|---|
| `string` | the string itself |
| `bool` | `true` or `false` |
| `IFormattable` (numbers, dates, and so on) | invariant-culture text |
| `null` | empty |
| any other type | `TemplateRenderException` naming the path and the tag position |

### Truth rule for `#if`

A condition is false when it is missing in non-strict mode, `null`, `false`, an empty string, numeric zero (`int`, `long`, `double`, `decimal`, `float`, `short`, `byte`, `sbyte`, `ushort`, `uint`, `ulong`), or an `ICollection` with `Count` 0. It is true otherwise; a whitespace-only string is not empty.

### Missing keys

| Mode | Missing key behavior |
|---|---|
| Non-strict (`strict: false`) | Renders empty and adds the dotted path once, in first-seen order, to `RenderResult.MissingKeys`. An existing key whose value is `""` is not missing. |
| Strict (`strict: true`) | Throws `TemplateRenderException` with the path and the 1-based line and column of the tag. |

In strict mode a missing `#if` condition also throws; the else branch is not rendered.

### HTML mode

With `TemplateOutputMode.Html`, substituted values are encoded with `System.Net.WebUtility.HtmlEncode`; literal template text is never encoded. The template itself is trusted input, so only values are escaped. In `TemplateOutputMode.PlainText`, values are written unchanged.

### Render result and errors

`RenderResult.Output` is the rendered text and `RenderResult.MissingKeys` lists missing paths in first-seen order; strict mode throws instead of returning them. A missing key in strict mode or a value that cannot be formatted as text throws `TemplateRenderException` with `Path`, `Line` and `Column` pointing at the tag. Parse errors remain `TemplateSyntaxException`.

## Syntax

| Syntax | Meaning |
|---|---|
| `{{path}}` | Substitute the value at `path`. Whitespace inside the tag is allowed: `{{ path }}`. |
| `{{#if path}}` | Start a conditional block. |
| `{{else}}` | Start the else branch of the innermost open `{{#if}}`. At most one per block. |
| `{{/if}}` | Close the innermost open `{{#if}}`. |
| `\{{` | Render a literal `{{`; it is never parsed as a tag. |
| `\\` | Render a literal `\`. |

A path is one or more segments matching `[A-Za-z_][A-Za-z0-9_]*`, joined by `.` (for example `user.address.city`). Anything else inside `{{ }}` is a syntax error. A path walks nested `IReadOnlyDictionary<string, object?>` values only; there is no reflection over objects and no code evaluation. Substituted text is never parsed again.

`\` before any character other than `{` (followed by `{`) or `\` is kept as a literal backslash.

### Nesting limit

`TemplateOptions.MaxNestingDepth` must be in `[1, 64]` and is checked at parse time. A `{{#if}}` that would open deeper than the limit is a syntax error at its opening tag.

### Failure behavior

All invalid input throws at once:

| Exception | When |
|---|---|
| `ArgumentNullException` | `TemplateParser.Parse` gets a null `source` or `options`. |
| `ArgumentException` | An exception is given a null or blank message or path. |
| `ArgumentOutOfRangeException` | `TemplateOptions` gets `maxNestingDepth` outside `[1, 64]` or an output mode that is not `PlainText` or `Html`; an exception gets `line` or `column` less than 1. |
| `TemplateSyntaxException` | The source has an unterminated `{{`, an empty or invalid variable path, an unsupported directive, a stray `{{else}}` or `{{/if}}`, a repeated `{{else}}` in one block, an unmatched `{{#if}}`, or nesting above the limit. `Line` and `Column` are 1-based and point at the offending tag: an unmatched `{{#if}}` reports its opening tag, a stray `{{else}}` or `{{/if}}` reports itself, and an unterminated `{{` reports its start. |
| `TemplateRenderException` | A missing key in strict mode, or a value that cannot become text; `Path`, `Line` and `Column` identify the tag. |

## API overview

| Type | Kind | Purpose |
|---|---|---|
| `TemplateParser` | static class | `Template Parse(string source, TemplateOptions options)` scans the source in one pass and returns the parsed template. |
| `Template` | sealed class | The parsed, immutable template. `Options` returns the options it was parsed with and `Render(values)` renders it against values. |
| `RenderResult` | sealed class | The result of `Template.Render`: `Output` text and `MissingKeys` in first-seen order. |
| `TemplateOptions` | sealed class | Required `maxNestingDepth` in `[1, 64]`, `strict`, and `outputMode` (`PlainText` or `Html`). |
| `TemplateOutputMode` | enum | `PlainText` or `Html` (HTML-encoded substituted values; literal text is never encoded). |
| `TemplateSyntaxException` | sealed class | A parse error with `Line` and `Column`. |
| `TemplateRenderException` | sealed class | A render error with `Path`, `Line` and `Column`. |

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
