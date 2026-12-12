# AnointedAutomation.GrantKit

Jesus is King ✝️

Offline grant writing kit: a versioned answer bank with topic tags, word and character limit trimming, JSON and YAML
funder report templates, a program-data mapper with findings, a Candid-aligned organization profile and Markdown, text
and JSON renderers. No network calls.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.GrantKit`.

## Load a template

`TemplateLoader.FromJson(text)` and `TemplateLoader.FromYaml(text)` load the same model. Both check every rule before
they build the model, and a broken rule throws `GrantKitFormatException` with the 1-based line and column.

| Key | Rule |
|---|---|
| `schemaVersion` | 1 |
| `id`, `name` | Template id matching `^[a-z0-9][a-z0-9-]{0,63}$`, and a name |
| `sections` | At least one section: `id`, `title`, `fields` |
| field `id`, `label`, `type` | Id, label, and one of `text`, `number`, `date`, `list`, `table` |
| field `required` | Always present: `true` or `false` |
| field `source`, `bankTag` | Exactly one: a program-data path, or an answer bank tag |
| field `transform` | Optional, only with `source`: `sum`, `count`, `average`, `percent`, `join`, `date-format`, `round`, `currency` |
| field `limit` | Optional: `max` (1 or more) and `unit` (`words` or `characters`) |

An unknown key is an error. A field id must be unique across all sections.

### YAML subset

The YAML reader takes block mappings (`key: value`), block sequences (`- item`), plain, single-quoted and
double-quoted scalars (`\"`, `\\` and `\n` in double quotes), literal `|` and folded `>` block strings, and `#`
comments. Indent by 2 spaces; a tab or an odd indent is an error. Anchors, aliases, tags, flow style, merge keys,
complex keys and more than one document are errors with a line and a column.

Scalars stay text, and the loader converts them: `true` and `false` for a flag, a base-10 whole number for a count.

### The same template in both formats

```json
{
  "schemaVersion": 1,
  "id": "example-foundation-annual",
  "name": "Example foundation annual report",
  "sections": [
    {
      "id": "organization",
      "title": "Organization",
      "fields": [
        {
          "id": "org-name",
          "label": "Organization name",
          "type": "text",
          "required": true,
          "source": "organization.name",
          "limit": { "max": 80, "unit": "characters" }
        }
      ]
    }
  ]
}
```

```yaml
schemaVersion: 1
id: example-foundation-annual
name: Example foundation annual report
sections:
  - id: organization
    title: Organization
    fields:
      - id: org-name
        label: Organization name
        type: text
        required: true
        source: organization.name
        limit:
          max: 80
          unit: characters
```

Full documentation arrives with #880.
