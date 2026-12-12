# AnointedAutomation.GrantKit

Jesus is King ✝️

Offline grant writing kit for .NET: a versioned answer bank with topic tags, word and character limit checks, JSON and
YAML funder report templates, a program-data mapper with typed findings, a Candid-aligned organization profile, and
Markdown, plain text and JSON renderers. It makes no network call, holds no funder or Candid client and has no runtime
dependency beyond the BCL and `System.Text.Json`.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.GrantKit`.

## What Candid does and does not publish

- Candid states there is **no national common grant application form**. Common forms are made by regional or state
  groups of funders, such as the Minnesota Council on Foundations Common Grant. A template in this kit is a plain file
  that you write to match the form your funder uses.
- Candid does publish the **organization data** it can prepopulate into an application through its Premier API. This
  package models those organization facts as an input profile only.

The kit never calls Candid. A profile arrives as a file or an object you own.

Sources, read 2026-12-09:

- Candid states no national common application exists: https://learning.candid.org/?p=145718
- One regional example, the Minnesota Common Grant 2023:
  https://mcf.org/system/files/documents/2023-08/Minnesota%20Common%20Grant%202023%20FINAL_0.pdf
- The organization data Candid documents for prepopulation:
  https://developer.candid.org/docs/prepopulate-the-grant-application

## Quick start

```csharp
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Rendering;
using AnointedAutomation.GrantKit.Templates;

ReportTemplate template = TemplateLoader.FromYaml(File.ReadAllText("foundation-report.yaml"));
ProgramData data = ProgramData.FromJson(File.ReadAllText("program-data.json"));

InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
store.Save(new Answer(
    "mission",
    "Mission statement",
    new[] { "mission" },
    new[] { new AnswerVersion(1, "We feed hungry neighbors.", "staff", DateTimeOffset.UtcNow, null) },
    1,
    false));

ReportMapper mapper = new ReportMapper(store, new FixedGrantClock(DateTimeOffset.UtcNow), 365);
MappedReport report = mapper.Map(template, data, null);

string markdown = new MarkdownRenderer().Render(template, report);
```

`report.Findings` lists everything to fix before the deadline: a missing required value, a value of the wrong shape, a
value over the funder's limit, a stale answer. Every finding is a result, never an exception.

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
        },
        {
          "id": "mission",
          "label": "Mission statement",
          "type": "text",
          "required": true,
          "bankTag": "mission",
          "limit": { "max": 40, "unit": "words" }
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
      - id: mission
        label: Mission statement
        type: text
        required: true
        bankTag: mission
        limit:
          max: 40
          unit: words
```

Both files give the same `ReportTemplate`, and the same program data fills both identically.

## Program data

`ProgramData.FromJson(text)` reads one JSON object. A template field names its value by path: a dotted key walk, with
`[n]` for one item of a sequence.

```json
{
  "organization": { "name": "Grace Table" },
  "results": { "served": [120, 310] },
  "programs": [ { "name": "pantry" }, { "name": "tutoring" } ]
}
```

| Path | Value |
|---|---|
| `organization.name` | `Grace Table` |
| `results.served` | the sequence 120, 310 |
| `results.served[1]` | `310` |
| `programs[0].name` | `pantry` |

An absent path, an object where a value is expected, or a value a transform cannot read is a finding, never an
exception. A malformed path (`a..b`, `a[`, `a[x]`) is an argument error, because it is a template mistake.

## Answer bank

An `Answer` has a stable id, a title, topic tags and every version of the text. Versions are numbered from 1 with no
gaps, `latestVersion` names the current one, an answer can be retired, and `AnswerBank.ToJson` writes the whole bank in
a fixed order. `InMemoryAnswerBankStore` is the shipped store; implement `IAnswerBankStore` for your own database.

A field with a `bankTag` takes the answer whose tags carry that tag. When more than one current answer has the tag, the
newest `Latest.createdAt` wins, and the ordinal-smaller id breaks a tie, so the choice never depends on dictionary
order. A retired answer is never used. An answer older than the mapper's `staleAfterDays` still fills the field and adds
a `stale-answer` warning.

## Mapping rules

- A `source` field writes the value at its path. A sequence without a transform is written as its items joined by a
  comma and a space.
- A `transform` writes invariant text, so the same data gives the same bytes: `sum` adds a number sequence, `count`
  counts its items, `average` means it (up to 2 decimals, half away from zero), `percent` multiplies a number by 100 and
  adds `%`, `join` joins scalars with a comma and a space, `date-format` writes an ISO-8601 date as `yyyy-MM-dd`, `round`
  rounds a number to a whole number (half away from zero) and `currency` writes two decimals with thousands separators,
  with no currency symbol.
- A missing required value is a `missing-required` error; a missing optional value is a `path-not-found` warning.
- A value over its `limit` keeps its text and adds an `over-limit` warning that names the count, the maximum and the
  unit. `WordCounter.Whitespace` counts a word as a run of non-whitespace; `WordCounter.Unicode` also splits on
  punctuation except a hyphen and an apostrophe.
- The nine stable finding codes are `missing-required`, `path-not-found`, `type-mismatch`, `over-limit`, `stale-answer`,
  `trim-impossible`, `profile-unknown-field`, `profile-invalid-ein` and `sensitive-excluded`.

## Organization profile

`OrgProfileJson.Load(text)` reads one JSON object written with the field names Candid documents for application
prepopulation: `ein`, `organization_name`, `address_line_1`, `city`, `state`, `zip`, `website_url`, `year_founded`,
`mission`, `ntee_code`, `subsection_code`, `Programs` (with `name`, `description`, `target_population` and
`areas_served`), `total_revenue`, `expenses_total`, `board_chair_name` and `board_of_directors`. Matching is ordinal, so
the documented spelling is the contract.

```csharp
OrgProfile profile = OrgProfileJson.Load(File.ReadAllText("organization.json"));
MappedReport report = mapper.Map(template, data, profile);
```

A template field whose `source` starts with `profile.` reads the profile: `profile.mission`,
`profile.programs[0].name`, `profile.board_of_directors`. A profile path in a template that is mapped with no profile
is an `ArgumentException`, because nothing could fill it. The load findings of the profile come first in the report.

An unknown name, at the top level or inside a program (under `Programs[i].<name>`), is kept in `OrgProfile.Extra` and is a `profile-unknown-field` info finding. An employer identification
number that is not nine digits (with or without one dash) is a `profile-invalid-ein` warning naming the field, and
`OrgProfile.Ein` keeps the text as written. A value of the wrong shape is a `type-mismatch` warning and the property
stays null. Nothing is guessed and nothing is sent anywhere.

### Sensitive data

`demographics`, `race`, `ethnicity`, `gender` and `disability` load into `OrgProfile.Sensitive`. A report leaves them out
unless a template field names one value inside them by path: `profile.demographics.board_women_percent` includes that
number, while `profile.demographics` and `profile.demographics[*]` are a `sensitive-excluded` warning with no text.
Candid is never called.

## Renderers

`MarkdownRenderer`, `TextRenderer` and `JsonRenderer` implement `IReportRenderer.Render(template, report)`. Each writes
the template's section and field order, then a summary: how many fields are filled, missing or over a limit, with the
field ids; the count and maximum of each limited field; the answer versions used; and every finding. A missing field is
the line `Missing: Label (id)` in Markdown and text and `null` text in JSON. A renderer refuses a report made from another
template, or one that names a field the template does not have, with an `ArgumentException`.

## Determinism

Same inputs, same output, byte for byte: no `DateTime.Now`, no `Guid.NewGuid` and no random value in any output path.
Time comes from an injected `IGrantClock`, every renderer writes LF line endings and one trailing newline, and the
serializers write fixed property order. A run on another machine writes the same bytes.

## License

MIT. Copyright © Anointed Automation Corporation. Provided "as is" without warranty (see LICENSE).
