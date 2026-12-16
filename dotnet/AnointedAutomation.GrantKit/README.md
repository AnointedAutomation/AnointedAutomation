# AnointedAutomation.GrantKit
Jesus is King ✝️

Offline grant writing kit for .NET: a versioned answer bank with topic tags, word and character limit checks, JSON and
YAML funder report templates, a program-data mapper with typed findings, a Candid-friendly organization profile, and
Markdown, plain text and JSON renderers. It makes no network call, holds no funder or Candid client and has no runtime
dependency beyond the BCL and `System.Text.Json`.

## Install

MIT licensed. Targets net10.0 and needs the .NET 10 SDK.

```bash
dotnet add package AnointedAutomation.GrantKit
```

## Quick start

Add the namespaces you use:

```csharp
using System;
using AnointedAutomation.GrantKit;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Rendering;
using AnointedAutomation.GrantKit.Templates;
```

This is one small template, one bank answer and one program data object. It writes a report, and every problem it
meets would be a finding rather than an exception.

<!-- ReadmeExampleTests.QuickStart_RunsAndProducesReport runs this block as written, and
ReadmeExampleTests.Readme_QuickStartOutputMatchesTheRenderedReport checks the report printed below against what it
writes. Keep them in step. -->
```csharp
string templateYaml = @"schemaVersion: 1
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
      - id: mission
        label: Mission statement
        type: text
        required: true
        bankTag: mission
        limit:
          max: 40
          unit: words";

string programJson = @"{ ""organization"": { ""name"": ""Grace Table"" } }";

ReportTemplate template = TemplateLoader.FromYaml(templateYaml);
ProgramData data = ProgramData.FromJson(programJson);

InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
store.Save(new Answer(
    "mission",
    "Mission statement",
    new string[] { "mission" },
    new AnswerVersion[]
    {
        new AnswerVersion(
            1,
            "We feed hungry neighbors.",
            "staff",
            new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero),
            null),
    },
    1,
    false));

IGrantClock clock = new FixedGrantClock(new DateTimeOffset(2026, 12, 12, 0, 0, 0, TimeSpan.Zero));
ReportMapper mapper = new ReportMapper(store, clock, 365);
MappedReport report = mapper.Map(template, data, null);

string markdown = new MarkdownRenderer().Render(template, report);
```

The Markdown it writes:

```markdown
# Example foundation annual report

## Organization

### Organization name

Grace Table

### Mission statement

We feed hungry neighbors.

## Summary

- Filled: 2
- Missing: 0
- Over limit: 0

### Missing

- none

### Over limit

- none

### Limits

| Field | Count | Max | Unit |
| --- | --- | --- | --- |
| mission | 4 | 40 | words |

### Answers used

| Field | Answer | Version |
| --- | --- | --- |
| mission | mission | 1 |

### Findings

No findings.
```

## Answer bank

An `Answer` has a stable id (`^[a-z0-9][a-z0-9-]{0,63}# AnointedAutomation.GrantKit
Jesus is King ✝️

Offline grant writing kit for .NET: a versioned answer bank with topic tags, word and character limit checks, JSON and
YAML funder report templates, a program-data mapper with typed findings, a Candid-friendly organization profile, and
Markdown, plain text and JSON renderers. It makes no network call, holds no funder or Candid client and has no runtime
dependency beyond the BCL and `System.Text.Json`.

## Install

MIT licensed. Targets net10.0 and needs the .NET 10 SDK.

```bash
dotnet add package AnointedAutomation.GrantKit
```

## Quick start

Add the namespaces you use:

```csharp
using System;
using AnointedAutomation.GrantKit;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Rendering;
using AnointedAutomation.GrantKit.Templates;
```

This is one small template, one bank answer and one program data object. It writes a report, and every problem it
meets would be a finding rather than an exception.

<!-- ReadmeExampleTests.QuickStart_RunsAndProducesReport runs this block as written, and
ReadmeExampleTests.Readme_QuickStartOutputMatchesTheRenderedReport checks the report printed below against what it
writes. Keep them in step. -->
```csharp
string templateYaml = @"schemaVersion: 1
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
      - id: mission
        label: Mission statement
        type: text
        required: true
        bankTag: mission
        limit:
          max: 40
          unit: words";

string programJson = @"{ ""organization"": { ""name"": ""Grace Table"" } }";

ReportTemplate template = TemplateLoader.FromYaml(templateYaml);
ProgramData data = ProgramData.FromJson(programJson);

InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
store.Save(new Answer(
    "mission",
    "Mission statement",
    new string[] { "mission" },
    new AnswerVersion[]
    {
        new AnswerVersion(
            1,
            "We feed hungry neighbors.",
            "staff",
            new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero),
            null),
    },
    1,
    false));

IGrantClock clock = new FixedGrantClock(new DateTimeOffset(2026, 12, 12, 0, 0, 0, TimeSpan.Zero));
ReportMapper mapper = new ReportMapper(store, clock, 365);
MappedReport report = mapper.Map(template, data, null);

string markdown = new MarkdownRenderer().Render(template, report);
```

The Markdown it writes:

```markdown
# Example foundation annual report

## Organization

### Organization name

Grace Table

### Mission statement

We feed hungry neighbors.

## Summary

- Filled: 2
- Missing: 0
- Over limit: 0

### Missing

- none

### Over limit

- none

### Limits

| Field | Count | Max | Unit |
| --- | --- | --- | --- |
| mission | 4 | 40 | words |

### Answers used

| Field | Answer | Version |
| --- | --- | --- |
| mission | mission | 1 |

### Findings

No findings.
```

), a title, topic tags and every version of its text. A version
carries its number (`version`), text, `AuthorLabel`, `createdAt` (UTC), `wordCount` and `UsedForNote`.

- Versions are numbered 1, 2, 3 and so on with no gaps. `Versions` keeps the history and `Latest` is the current one.
- `AnswerBank.Add(id, title, tags, text, authorLabel, usedForNote)` creates version 1. `AddVersion` adds the next
  number, the highest number plus one, and makes it latest. `Get(id, version)` reads a version, or the latest when the
  version is null; `Latest(id)` reads the latest wording.
- `Rollback(id, version)` **rolls back** to an earlier version without deleting history. `latestVersion` says which
  version is current; a rollback to the current or a later version is an `ArgumentException`.
- `Retire(id)` **retires** an answer: it leaves `FindByTags` and takes no new version, and the bank keeps it for its
  history and JSON. `Unretire(id)` brings it back.
- Tags are trimmed, stored lower-case, de-duplicated and sorted in ordinal order. `FindByTags(tags, TagMatch.Any)` and
  `TagMatch.All` search them in id order without retired answers, and a `TagMatch.None` lookup is rejected.
  `RenameTag(from, to)` and `MergeTags(from, to)` update every answer that carries a tag and return the count changed.
- `InMemoryAnswerBankStore` is the shipped store: `Save`, `Find` and `All`. Implement `IAnswerBankStore` to keep the
  bank in your own database. `Save` replaces the answer with the same id.
- `AnswerBank.ToJson()` and `AnswerBankJson.Export(bank)` **export** the whole bank in a fixed order: `schemaVersion`
  1, then every answer in id order, so the same bank gives the same bytes. `AnswerBankJson.Import(json, store, clock)`
  **imports** a bank file into an empty store and returns the bank. The schema is `schemaVersion`, then `answers[]`
  with `id`, `title`, `tags`, `latestVersion`, `retired` and `versions[]` (`version`, `text`, `authorLabel`,
  `createdAt`, `wordCount`, `usedForNote`). Import recomputes `wordCount`, parses `createdAt` with the exact ISO 8601
  `O` format, and refuses an unknown property, another schema version, a wrong value kind, a duplicate id, a version gap,
  a `latestVersion` outside the versions and a word count that does not match its text with a `GrantKitFormatException`
  that names the JSON path, line and column. Malformed JSON keeps the parser's `JsonException`.
- `AnswerBank.Latest(id, options)` returns the current version trimmed to a limit, as the Trimming section shows.

A template field with a `bankTag` takes the answer whose tags carry that tag, and a retired answer is skipped. When
several live answers carry it, which one wins depends on the entry point:

- `new ReportMapper(...).Map(template, data, profile)` uses the newest `Latest.createdAt`, and the ordinal-smaller id
  breaks a tie. The run adds no finding for it.
- `ReportMapper.Map(template, jsonElement, bank, options)` uses the lowest id, and the run adds an Info
  `ambiguous-bank-tag` finding.

Neither rule depends on dictionary order, so the same bank always gives the same report.

## Trimming

`AnswerTrimmer.Trim(text, new TrimOptions(limit, WordCounting.Whitespace))` cuts one answer to a funder's limit. The
result is a `TrimResult` with `Text`, `fits`, `trimmed`, `originalCount`, `finalCount`, `RemovedSegments` and, when the
text cannot be cut, one `trim-impossible` finding. Nothing is cut silently: every removed piece is named.

- A **word** limit counts runs of non-whitespace with `WordCounting.Whitespace`; `WordCounting.Unicode` also splits on
  punctuation except a hyphen and an apostrophe, which is how some funder forms count.
- A **character** limit counts grapheme clusters (`StringInfo.LengthInTextElements`), so an emoji or an accented letter
  counts as one character.
- The trimmer keeps the longest prefix of **whole sentences** that fits. If the next sentence does not fit, it keeps
  the longest prefix of that sentence's **clauses**, and ends the text with a full stop.
- A sentence ends at `.`, `!` or `?` (then an optional closing `"`, `'` or `)`) followed by whitespace or the end. It
  does not end after `Mr`, `Mrs`, `Ms`, `Dr`, `St`, `Jr`, `Sr`, `Inc`, `Ltd`, `Co`, `vs`, `etc`, `e.g`, `i.e`, `No`,
  `U.S` or a single capital letter. A clause ends at `;`, `:`, `,` or a spaced hyphen. A Markdown link `[text](url)` is
  never split.
- Text whose first sentence alone is over the limit comes back unchanged with a `trim-impossible` error, because a cut
  there would lose meaning. This is the only case where the text keeps its full length.

These sentence rules are English only. The abbreviations above are the whole list.

## Templates

`TemplateLoader.FromJson(text)` and `TemplateLoader.FromYaml(text)` load the same `ReportTemplate`. Both check every
rule before they build the model, and a broken rule throws `GrantKitFormatException` with the 1-based line and column.

| Key | Rule |
|---|---|
| `schemaVersion` | 1 |
| `id`, `name` | Template id matching `^[a-z0-9][a-z0-9-]{0,63}$`, and a name |
| `sections` | At least one section: `id`, `title`, `fields` |
| field `id`, `label`, `type` | Id, label, and one of `text`, `number`, `date`, `list`, `table` |
| field `required` | Always present: `true` or `false` |
| field `source`, `bankTag` | Exactly one: a program-data path, or an answer bank tag |
| field `transform` | Optional, only with `source`: see Paths and transforms |
| field `limit` | Optional: `max` (1 or more) and `unit` (`words` or `characters`) |

An unknown key is an error. A field id must be unique across all sections. `ReportTemplate.ToJson()` writes the
template back in a fixed order.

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
          "source": "organization.name"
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
      - id: mission
        label: Mission statement
        type: text
        required: true
        bankTag: mission
        limit:
          max: 40
          unit: words
```

Both files give the same `ReportTemplate`, and the same program data fills both the same way.

## Paths and transforms

`ProgramData.FromJson(text)` reads one JSON object. A field `source` is a path: a dotted key walk, with `[n]` for one
item of a sequence, `[*]` for every item, or `[name=value]` for every item whose property `name` reads as `value`.
A malformed path (`a..b`, `a[`, `a[x]`) is an `ArgumentException`, because it is a template
mistake; a path with no value is a finding. `DataPath.Parse` reads the same grammar and `PathResolver.Resolve`
returns every matching value in document order.

Program data:

```json
{
  "organization": { "name": "Grace Table" },
  "results": { "served": [120, 310] },
  "programs": [ { "name": "pantry" }, { "name": "tutoring" } ],
  "started": "2026-12-01",
  "rate": 0.25,
  "raised": 1234.5,
  "reviews": 2.5
}
```

| Path | Value |
|---|---|
| `organization.name` | `Grace Table` |
| `results.served` | the sequence 120, 310 |
| `results.served[1]` | `310` |
| `programs[0].name` | `pantry` |
| `programs[*].name` | `pantry`, `tutoring` |

A sequence with no transform is written as its items joined by a comma and a space. A transform writes invariant text,
so the same data gives the same bytes on every machine. A transform is written `name` or `name:argument`;
`TransformRegistry.Parse` refuses an unknown name, a missing argument, an argument where none belongs and a bad
argument at load, so `round` with no digit count fails before a report is written:

| Transform | What it writes | Example path | Result |
|---|---|---|---|
| `sum` | the total of a number sequence | `results.served` | `430` |
| `count` | how many items a sequence holds | `results.served` | `2` |
| `average` | the mean of a number sequence, exact | `results.served` | `215` |
| `percent:<path>` | the source total over the argument path's total, one decimal | `rate` with `percent:total` | `25.0` |
| `join:<separator>` | the scalars of a sequence, the named separator between | `results.served` with `join:, ` | `120, 310` |
| `date-format:<.NET format>` | an ISO `yyyy-MM-dd` date with the named format | `started` with `date-format:dd MMMM yyyy` | `01 December 2026` |
| `round:<0-6>` | a number rounded to that many decimals, half away from zero | `reviews` with `round:0` | `3` |
| `currency:<ISO 4217>` | 2 decimals with thousands separators, then the code | `raised` with `currency:USD` | `1,234.50 USD` |

`TransformRegistry.IsKnown(name)` tells whether a name is one the kit knows; the loader rejects any other name, so a
typo fails before a report is written. A value a transform cannot read is a `type-mismatch` finding, never an exception.

## Mapping findings

`ReportMapper` fills a template in template order. Two entry points exist:

- `new ReportMapper(store, clock, staleAfterDays).Map(template, data, profile)` fills a template from a
  `ProgramData` object and, for the fields that name a `bankTag`, from the answer bank. `profile` may be null when no
  field names a `profile.` path.
- `ReportMapper.Map(template, jsonElement, bank, options)` takes a `JsonElement` program data object and a
  `MappingOptions` (clock, stale window, word counting). It trims a bank answer to the field limit and names every
  removed piece.

A normal outcome is a `MappingFinding`, never an exception. `MappedReport.Findings` holds them all, so one run lists
everything to fix before a deadline.

| Code | Severity | What it means |
|---|---|---|
| `missing-required` | Error | A required field has no value: no program data at its path, or no live answer with its tag. |
| `path-not-found` | Warning | An optional field has no value at its path or its tag. |
| `type-mismatch` | Error in the program-data run, Warning otherwise | The value is not what the field or its transform needs. The field stays empty. |
| `over-limit` | Warning, or Error when a bank answer cannot be trimmed | The text is longer than the funder's limit. Program data is never trimmed: its text is kept and the warning names the count and the maximum. A bank answer the trimmer cannot cut keeps its text and reports an error. |
| `stale-answer` | Warning | The answer's latest version is older than the mapper's window. It still fills the field. |
| `trim-impossible` | Error | The text cannot be cut to the limit without losing meaning, so it is kept whole. |
| `profile-unknown-field` | Info | The profile names a field the kit does not know. The value is kept in `OrgProfile.Extra`. |
| `profile-invalid-ein` | Warning | The employer identification number is not nine digits, with or without one dash. The text is kept as written. |
| `sensitive-excluded` | Warning | A template field names a sensitive group as a whole, so nothing is written. |
| `ambiguous-bank-tag` | Info | The `JsonElement` run only: more than one live answer carries the tag, so the lowest id was used. The template-plus-profile run takes the newest answer instead and adds no finding. |

## Organization profile and Candid

Candid states there is no national common grant application, only regional or state ones made by groups of funders
(https://learning.candid.org/?p=145718). GrantKit models the organization fields Candid documents for prepopulating
applications (https://developer.candid.org/docs/prepopulate-the-grant-application) as an input file only.
GrantKit never calls Candid and is not a Candid standard.

`OrgProfileJson.Load(text)` reads one JSON object with the names Candid documents: `ein`, `organization_name`,
`address_line_1`, `city`, `state`, `zip`, `website_url`, `year_founded`, `mission`, `ntee_code`, `subsection_code`,
`Programs` (with `name`, `description`, `target_population` and `areas_served`), `total_revenue`, `expenses_total`,
`board_chair_name` and `board_of_directors`. Matching is ordinal, so the documented spelling is the contract. An
unknown name is kept in `OrgProfile.Extra` with a `profile-unknown-field` finding, and a value of the wrong shape is a
`type-mismatch` finding with the property left null. Nothing is guessed and nothing is sent anywhere.

```csharp
OrgProfile profile = OrgProfileJson.Load(File.ReadAllText("organization.json"));
MappedReport report = mapper.Map(template, data, profile);
```

A field whose `source` starts with `profile.` reads the profile: `profile.mission`, `profile.programs[0].name`,
`profile.board_of_directors`. A template that names a `profile.` path and is mapped with no profile is an
`ArgumentException`, because nothing could fill it. The profile's load findings come first in the report.

### Sensitive data

`demographics`, `race`, `ethnicity`, `gender` and `disability` load into `OrgProfile.Sensitive`, and a report leaves
them out unless a field names one value inside them by path: `profile.demographics.board_women_percent` writes that
number, while `profile.demographics` and `profile.demographics[*]` are a `sensitive-excluded` warning with no text.

## Rendering

`MarkdownRenderer`, `TextRenderer` and `JsonRenderer` implement `IReportRenderer.Render(template, report)`. Each writes
the template's section and field order, then a summary: how many fields are filled, missing or over a limit, with their
ids; the count and maximum of each limited field; the answer versions used; and every finding. A missing field is the
line `Missing: Label (id)` in Markdown and text, and `null` text in JSON. A renderer refuses a report made from another
template, or one that names a field the template does not have, with an `ArgumentException`.

The output is deterministic: LF line endings, one trailing newline, fixed JSON property order, and time only from the
injected `IGrantClock`. The same inputs write the same bytes on every machine and in every run.

## Limits

- **Offline only.** The kit makes no network call and holds no funder, Candid or AI client. You bring the template, the
  answers, the program data and the profile.
- **English only.** The trimming sentence and clause rules and the abbreviation list are English. Other languages cut
  at the same punctuation, which may be wrong for them.
- **No document output.** There is no PDF or Word writer. Render Markdown or text, then paste it into the funder's form.
- **No form filling.** No funder accepts a GrantKit file. A template is your copy of the funder's questions, written by
  you to match their form.
- **No Candid call.** The profile follows the field names Candid documents for prepopulation, but the kit never contacts
  Candid and is not a Candid standard.
- **No reputation or eligibility check.** The kit does not score a proposal, decide whether a funder will accept it, or
  check a program against a funder's rules.

## License

MIT. Copyright © Anointed Automation Corporation. Provided "as is" without warranty (see LICENSE). Source:
https://github.com/AnointedAutomation/AnointedAutomation/tree/master/dotnet/AnointedAutomation.GrantKit
