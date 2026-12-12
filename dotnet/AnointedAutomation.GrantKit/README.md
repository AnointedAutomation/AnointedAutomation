# AnointedAutomation.GrantKit
Jesus is King ✝️

Reusable grant answers for .NET, with no runtime dependencies. `AnswerBank` keeps answers to common grant questions
(mission, need, outcomes, evaluation, sustainability, board) as numbered versions with an author label, a date, a word
count and a free-text note of where the wording was used. Every answer carries case-insensitive topic tags, so a team
can search by tag, rename a tag, merge two tags, pin an earlier wording with a rollback, and retire an answer without
losing its history. The whole bank imports and exports as schema-versioned JSON, byte for byte the same on every run.

`ReportMapper.Map` puts that bank to work: it fills a funder report template from one set of program data, resolves each
field's data path to every value it reaches, applies its named transform, fills a tagged field from an answer in the bank,
trims that answer to the field's limit and says exactly what is still missing, mistyped, over the limit or stale.
Program-data text is never cut, because a number or a name must not lose characters.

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

## Model

| Type | Members | Notes |
|---|---|---|
| `AnswerBank` | `Add`, `AddVersion`, `Get`, `Latest`, `Rollback`, `Retire`, `Unretire`, `FindByTags`, `RenameTag`, `MergeTags`, `ToJson`, `Clock` | The operations of the bank. |
| `Answer` | `Id`, `Title`, `Tags`, `latestVersion`, `retired`, `Versions` | One question's answer; immutable. |
| `AnswerVersion` | `version`, `Text`, `AuthorLabel`, `createdDate`, `wordCount`, `UsedForNote` | One wording; immutable. |
| `TagMatch` | `None`, `All`, `Any` | How a tag search combines its tags; `None` is the undetermined value and a search rejects it. |
| `IAnswerBankStore` | `All()`, `Find(id)`, `Save(answer)` | Where the answers are kept. |
| `InMemoryAnswerBankStore` | `All()`, `Find(id)`, `Save(answer)` | A store for tests and one run; it answers in id order. |
| `IGrantClock` / `FixedGrantClock` | `utcNow` | The only source of time for a version date and a map date. |
| `AnswerBankJson` | `Export(bank)`, `Import(json, store, clock)` | The whole bank as JSON, with a position for every format error. |
| `GrantKitFormatException` | `Path`, `line`, `column` | A file that is valid JSON but breaks the kit's format. |
| `ReportTemplate` / `TemplateSection` / `TemplateField` | `Id`, `Name`, `schemaVersion`, `Sections`; `Id`, `Title`, `Fields`; `Id`, `Label`, `type`, `required`, `SourcePath`, `BankTag`, `Transform`, `Limit` | One funder form, its sections and its fields, in form order. |
| `TemplateLoader` | `FromJson(json)`, `FromYaml(yaml)` | Reads a template file in either format, validating every path and transform with the file position. |
| `FieldType` | `None`, `Text`, `Number`, `Date`, `List`, `Table` | What a template field holds; `None` is the undetermined value. |
| `Limit` / `LimitUnit` | `max`, `unit`; `None`, `Words`, `Characters` | The most a field takes; `None` is the undetermined unit. |
| `DataPath` / `DataPathSegment` | `Parse`, `Root`, `Segments`, `ToString`; `Name`, `selector`, `index`, `FilterName`, `FilterValue` | A path into the program data, parsed once. |
| `SelectorKind` | `None`, `NoSelector`, `Index`, `All`, `Filter` | What a segment takes from the value its name reached. |
| `PathResolver` / `PathResult` | `Resolve(path, programData)`; `found`, `Values`, `FailedAt` | Every matching value, flattened in document order. |
| `TransformRegistry` / `TransformSpec` / `TransformOutcome` | `Names`, `IsKnown`, `Parse`, `Apply`; `Name`, `Argument`, `ArgumentPath`; `status`, `Text`, `Message` | The named transforms and what one did. |
| `TransformStatus` | `None`, `Value`, `NoValue`, `TypeMismatch` | The result of a transform. |
| `AnswerTrimmer` / `TrimOptions` / `TrimResult` | `Trim(text, options)`; `Limit`, `wordCounting`; `Text`, `fits`, `trimmed`, `originalCount`, `finalCount`, `RemovedSegments`, `Finding` | Cuts an answer at sentence and clause boundaries and names what it removed. |
| `WordCounter` / `WordCounting` | `Count(text, wordCounting)`; `None`, `Whitespace`, `Unicode` | The one word-count rule the kit uses. |
| `ReportMapper` | `Map(template, programData, bank, options)`, `Map(template, programData, profile, bank, options)` | Fills a template and returns the findings; the profile fills `profile.` paths. |
| `OrgProfile` / `OrgProfileJson` / `OrgProgram` | `Ein`, `einValid`, `Name`, `Mission`, `Programs`, `totalRevenue`, `Extra`, `Json`; `Load(json)`; `Name`, `Description`, `TargetPopulation`, `AreasServed` | The Candid-aligned organization facts, with the raw document kept for `profile.` paths. |
| `MarkdownRenderer` | `Render(template, report)` | Writes the report, the summary tables and the findings, deterministically. |
| `MappingOptions` | `Clock`, `staleAfter`, `wordCounting` | The clock, the age that makes an answer stale and the word-count rule. |
| `MappedReport` / `MappedField` | `TemplateId`, `mappedAt`, `Fields`, `Findings`, `IsComplete`, `ToJson`; `FieldId`, `SectionId`, `Text`, `SourcePath`, `AnswerId`, `answerVersion`, `count`, `Limit` | The filled report and one field of it. |
| `MappingFinding` / `FindingCodes` / `FindingSeverity` | `code`, `severity`, `FieldId`, `Path`, `Message`, `RemovedSegments`, `WireName`; the code constants; `Info`, `Warning`, `Error` | One thing a map or a trim found. |

## Versions

A version number starts at 1 and increases by one; the caller never supplies it. `Add` creates version 1, `AddVersion`
creates the next number and makes it the latest, `Rollback` moves the latest pointer back to an earlier number, and
`AddVersion` after a rollback creates the highest number plus one. No version is ever deleted, so a team can always see
which wording was used for which funder.

```csharp
using System;
using System.Collections.Generic;
using AnointedAutomation.GrantKit.Bank;

AnswerBank bank = new AnswerBank(
    new InMemoryAnswerBankStore(),
    new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)));

bank.Add(
    "mission",
    "Mission statement",
    new List<string> { "mission", "board" },
    "We help people in need.",
    "AF",
    null);

bank.AddVersion("mission", "We help neighbours in need, every day.", "AF", "Funder: Example Trust");
bank.Rollback("mission", 1);

Console.WriteLine(bank.Latest("mission").Text);        // We help people in need.
Console.WriteLine(bank.Get("mission", 2).Text);        // We help neighbours in need, every day.
Console.WriteLine(bank.Get("mission", 2).wordCount);   // 7
```

## Tags

A topic tag is trimmed and lower-cased with the invariant culture, so `Mission`, `mission` and ` MISSION ` are one tag.
`FindByTags(tags, TagMatch.All)` returns the answers with every tag, `TagMatch.Any` the answers with at least one, both
in id order with the ordinal rule and both without retired answers.

```csharp
IReadOnlyList<Answer> both = bank.FindByTags(new List<string> { "mission", "board" }, TagMatch.All);
IReadOnlyList<Answer> either = bank.FindByTags(new List<string> { "mission", "outcomes" }, TagMatch.Any);

bank.RenameTag("outcomes", "impact");                     // the number of answers changed
bank.MergeTags(new List<string> { "impact", "results" }, "outcomes");
```

`Retire` keeps the answer in `Get` and in the JSON, and takes it out of `FindByTags`; a retired answer takes no new
version until `Unretire`.

## Report templates

A `ReportTemplate` is a funder form: a schema version of 1, an id, a name and its `TemplateSection`s in form order, each
with its `TemplateField`s. A field takes its text from exactly one source, a program-data `SourcePath` or an answer-bank
`BankTag`, and its type is one of `Text`, `Number`, `Date`, `List` or `Table`. A field refuses a transform without a
source, both sources or neither, and a broken limit when it is made, so a bad template fails at load and never in the
middle of a report.

`TemplateLoader.FromJson` and `TemplateLoader.FromYaml` read the same model; the loader refuses an unknown property, a
missing or blank name, an empty section, a field id used in two sections, a limit that is not words or characters, and a
transform name or argument that `TransformRegistry` cannot read. See [Load a template](#load-a-template) for the keys
and the YAML subset. `new MarkdownRenderer().Render(template, report)` then writes the report with its summary tables,
the limit count of each limited field and the answer versions used.

## Paths

Program data is plain JSON supplied by the caller. A path is a dotted list of segments, and a segment may take one
selector: an array index, every item, or an equality filter.

```
path     := segment ('.' segment)*
segment  := name selector?
name     := [A-Za-z_][A-Za-z0-9_-]*
selector := '[' (digits | '*' | name '=' value) ']'
value    := any characters except ']'
```

So `programs[name=Youth].participants` is the participants of every program named exactly `Youth`,
`programs[*].budget` is the budget of every program in document order, and `programs[0].name` is the name of the first
program. The first segment is a property of the document root. A filter compares with the ordinal rule against the
element property's string form: its JSON string, or the raw text of a number or a boolean.

`PathResolver.Resolve` returns every matching value, flattened in document order, with `found` false and `FailedAt`
naming the canonical prefix where resolution stopped. A selector on a value of another shape reaches nothing; it is not
an exception. A path that starts with `profile` is resolved against the `OrgProfile` passed to `ReportMapper.Map`, so
`profile.mission` and `profile.programs[0].name` read the loaded organization profile.

## Transforms

A transform is a pure named function from the values a path reached to text. A template writes it as `name` or
`name:argument`. Numbers are `decimal`, and every number is written with the invariant culture.

| Transform | Reads | Argument | Example |
|---|---|---|---|
| `sum` | numbers | none | `[40, 25]` gives `65` |
| `average` | numbers | none | `[12000.50, 8000.25]` gives `10000.375` |
| `count` | any values; an array counts its items | none | `programs` gives `2` |
| `percent` | numbers | optional path of the denominator | `40` of `[40, 25]` gives `61.5`; without a denominator `25` gives `25%` |
| `join` | text, numbers and booleans | separator, default `, ` | `["a", "b"]` gives `a, b` |
| `date-format` | one ISO date, `yyyy-MM-dd` | a date format, default `yyyy-MM-dd` | `2026-01-15` gives `15/01/2026` at `dd/MM/yyyy` |
| `round` | one number | decimals, 0 to 6 | `12.345` at `2` gives `12.35` |
| `currency` | one number | three-letter upper-case code | `12000.5` gives `12,000.50 USD` |

A date format holds the tokens `yyyy`, `yy`, `MMM`, `MM`, `M`, `dd`, `d`, `HH`, `H`, `mm`, `m`, `ss`, `s` and the
literal characters `-`, `/`, `.`, `:`, `,`, `T`, ` ` and `_`; any other format is refused at load. A transform that
meets values of another shape returns `TypeMismatch` with a message, never an exception: the mapper turns it into a
finding. With no transform, one value renders as its string form and several values join with `, `.

## Limits and findings

`ReportMapper.Map(template, programData, bank, options)` returns a `MappedReport` with every field of the template in
template order, filled or not, and every finding in template order and then code order:

| Code | Severity | When |
|---|---|---|
| `missing-required` | Error | A required field has no value, from its path, its transform or the bank. |
| `path-not-found` | Warning | An optional field has no value. |
| `type-mismatch` | Error | The value is not the shape the field or its transform reads. |
| `over-limit` | Warning, or Error when the answer cannot be cut | The text is longer than the field's limit. |
| `stale-answer` | Warning | The answer version used is older than `MappingOptions.staleAfter`. |
| `ambiguous-bank-tag` | Info | Several answers carry the tag; the map used the lowest id. |
| `trim-impossible` | Error | The first sentence alone is longer than the field's limit. |

A field that carries a bank tag uses the answer with the lowest id among those that carry the tag, never a retired one,
and records the answer id and version in the report. A bank answer over the limit is trimmed at a sentence boundary
first and a clause boundary second, and the finding lists every removed segment; an answer whose first sentence alone
is too long keeps its text and gets an Error finding. Program-data text is never cut. A null bank is refused up front
when any field carries a tag. The report JSON is byte-identical for the same inputs and clock.

```csharp
using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Trimming;

AnswerBank bank = new AnswerBank(
    new InMemoryAnswerBankStore(),
    new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)));
bank.Add("mission", "Mission statement", new List<string> { "mission" }, "We help people in need.", "AF", null);

ReportTemplate template = TemplateLoader.FromJson(templateJson);

using JsonDocument data = JsonDocument.Parse(programDataJson);
MappedReport report = ReportMapper.Map(
    template,
    data.RootElement,
    bank,
    new MappingOptions(
        new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)),
        TimeSpan.FromDays(365),
        WordCounting.Whitespace));

Console.WriteLine(report.Fields[0].Text);   // 65
Console.WriteLine(report.ToJson());          // the fields and the findings
```

## JSON

`AnswerBankJson.Export` returns the bank's JSON and `AnswerBankJson.Import` reads it into an empty store. The schema is
fixed: `schemaVersion` 1, then `answers[]` with `id`, `title`, `tags`, `latestVersion`, `retired` and `versions[]`
(`version`, `text`, `authorLabel`, `createdAt`, `wordCount`, `usedForNote`). A version carries its word count, and an
import recomputes it and refuses a file whose count does not match the text, so a hand-edited file cannot pass as valid.
`createdAt` must be the exact form the export writes (ISO 8601 with an offset, `2026-12-10T00:00:00.0000000+00:00`); a
local date or an instant with no offset is refused.

```json
{
  "schemaVersion": 1,
  "answers": [
    {
      "id": "mission",
      "title": "Mission statement",
      "tags": ["mission", "board"],
      "latestVersion": 1,
      "retired": false,
      "versions": [
        {
          "version": 1,
          "text": "We help people in need.",
          "authorLabel": "AF",
          "createdAt": "2026-12-10T00:00:00.0000000+00:00",
          "wordCount": 5,
          "usedForNote": null
        }
      ]
    }
  ]
}
```

Export, import, export gives byte-identical JSON: answers are written in id order, the keys are fixed, the dates come
from the injected clock and nothing reads the machine clock or a random value.

An import refuses, with `GrantKitFormatException` and the JSON path:

- an unknown property, for example `unknown.property` at `answers[0].colour`;
- a `schemaVersion` other than 1;
- a `wordCount` that does not match its text;
- a value of the wrong JSON type, a blank id, title, tag, text or author label, duplicate ids, and versions that are
  not numbered 1 up.

Malformed JSON is refused with the `JsonException` of `System.Text.Json`, which carries `LineNumber` and
`BytePositionInLine`.

## License

MIT. See the repository's LICENSE. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.GrantKit
