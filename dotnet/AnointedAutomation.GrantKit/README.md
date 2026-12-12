# AnointedAutomation.GrantKit
Jesus is King ✝️

Reusable grant answers for .NET, with no runtime dependencies. `AnswerBank` keeps answers to common grant questions
(mission, need, outcomes, evaluation, sustainability, board) as numbered versions with an author label, a date, a word
count and a free-text note of where the wording was used. Every answer carries case-insensitive topic tags, so a team
can search by tag, rename a tag, merge two tags, pin an earlier wording with a rollback, and retire an answer without
losing its history. The whole bank imports and exports as schema-versioned JSON, byte for byte the same on every run.

`ReportMapper.Map` puts that bank to work: it fills a funder report template from one set of program data, resolves each
field's path, applies its named transform, fills a tagged field from the newest answer, trims the text to the field's
limit and says exactly what is still missing, mistyped, over the limit or stale.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.GrantKit`.

## Model

| Type | Members | Notes |
|---|---|---|
| `AnswerBank` | `Add`, `AddVersion`, `Get`, `Latest`, `Rollback`, `Retire`, `Unretire`, `FindByTags`, `RenameTag`, `MergeTags`, `ToJson`, `Clock` | The operations of the bank. |
| `Answer` | `Id`, `Title`, `Tags`, `latestVersion`, `retired`, `Versions` | One question's answer; immutable. |
| `AnswerVersion` | `version`, `Text`, `AuthorLabel`, `createdDate`, `wordCount`, `UsedForNote` | One wording; immutable. |
| `TagMatch` | `None`, `All`, `Any` | How a tag search combines its tags; `None` is the undetermined value and a search rejects it. |
| `IAnswerBankStore` | `All()`, `Find(id)`, `Save(answer)` | Where the answers are kept. |
| `InMemoryAnswerBankStore` | `All()`, `Find(id)`, `Save(answer)` | A store for tests and one run; it answers in id order. |
| `IGrantClock` / `FixedGrantClock` | `utcNow` | The only source of time for a version date. |
| `AnswerBankJson` | `Export(bank)`, `Import(json, store, clock)` | The whole bank as JSON, with a position for every format error. |
| `GrantKitFormatException` | `Path`, `Line`, `Column` | A bank file that is valid JSON but breaks the bank format. |
| `ReportTemplate` / `ReportField` | `Id`, `Name`, `Fields`; `Id`, `Label`, `Path`, `BankTag`, `Transform`, `TransformArgument`, `required`, `limit`, `limitUnit` | One funder form and its fields, in form order. |
| `ProgramDataPath` | `Parse`, `Resolve`, `Text` | A path into the program data, parsed once. |
| `Transforms` | `Names`, `IsKnown`, `IsArgumentValid`, `Apply` | The named transforms, and whether a name or an argument is valid. |
| `TextTrimmer` / `TrimResult` | `Trim`, `CountWords`; `Text`, `RemovedText`, `trimmed` | Cuts text to a field limit and names what it removed. |
| `ReportMapper` | `Map(template, programData, bank, options)` | Fills a template and returns the findings. |
| `MappedReport` / `MappedField` | `TemplateId`, `Fields`, `Findings`, `IsComplete`, `ToJson`; `Id`, `Label`, `Text`, `answerVersion` | The filled report and one field of it. |
| `Finding` / `FindingCode` | `code`, `FieldId`, `Path`, `Message`, `RemovedText`, `WireName`; `MissingRequired`, `PathNotFound`, `TypeMismatch`, `OverLimit`, `StaleAnswer` | One thing a map found. |
| `MappingOptions` | `Clock`, `staleAnswerAfter` | The clock for the stale check and the age that makes an answer stale. |
| `LimitUnit` | `None`, `Characters`, `Words` | What a field limit counts; `None` is the undetermined value. |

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

A `ReportTemplate` is a funder form: an id, a name and its `ReportField`s in form order. A field takes its text from
exactly one source, a program-data `Path` or an answer-bank `BankTag`, and a field that carries a limit names its unit.
A field refuses an unknown transform, a transform argument the transform cannot read, a broken path, a limit without a
unit and a unit without a limit when it is made, so a bad template fails at load and never in the middle of a report.

## Paths

Program data is plain JSON supplied by the caller. A path is a dotted list of names, and a name may take one selector:
an array index or an equality filter on the items of an array.

```
path     := step ('.' step)*
step     := name selector?
name     := (letter | digit | '_' | '-')+
selector := '[' (digits | name '=' value) ']'
value    := any character except '[' , ']' and '.'
```

So `programs[name=Youth].participants` is the `participants` of the first program whose `name` is exactly `Youth`, and
`programs[0].budget.lines[1].amount` is the second budget line's amount of the first program. A filter compares with the
ordinal rule. `Resolve` returns `Found` with the value, `Missing` when a name, an index or a filter match is absent, or
`TypeMismatch` when the path meets a value of another shape.

## Transforms

A transform is a pure named function from a value to text. Numbers are `decimal`, and every number is written with the
invariant culture.

| Transform | Reads | Argument | Example |
|---|---|---|---|
| `sum` | an array of numbers | none | `[30, 40, 50]` gives `120` |
| `count` | an array | none | `[30, 40, 50]` gives `3` |
| `average` | a non-empty array of numbers | decimals, 0 to 6, default 2 | `[1, 2, 2]` gives `1.67` |
| `percent` | a number, read as a ratio | decimals, 0 to 6, default 1 | `0.425` gives `42.5%` |
| `join` | an array of strings | separator, default `, ` | `["a", "b"]` gives `a, b` |
| `date-format` | an ISO 8601 date | format, default `yyyy-MM-dd` | `2026-01-15T00:00:00Z` gives `15/01/2026` |
| `round` | a number | decimals, 0 to 6, default 0 | `2.5` gives `3` |
| `currency` | a number | a code, for example `USD` | `25000.5` gives `25,000.50 USD` |

A date format holds the tokens `yyyy`, `yy`, `MMM`, `MM`, `M`, `dd`, `d`, `HH`, `H`, `mm`, `m`, `ss`, `s` and the
literal characters `-`, `/`, `.`, `:`, `,`, `T`, ` ` and `_`; any other format is refused at load. An input date is read
with the exact patterns `O`, `yyyy-MM-dd'T'HH:mm:ssK`, `yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK` and `yyyy-MM-dd`, so the same
data always gives the same text.

## Limits and findings

`ReportMapper.Map(template, programData, bank, options)` returns a `MappedReport` with every field of the template in form
order, filled or not, and a `Finding` for each problem, in field order:

| Code | When |
|---|---|
| `missing-required` | A required field has no value, from its path or from the bank. |
| `path-not-found` | An optional field has no value. |
| `type-mismatch` | The value is not the shape the field or its transform reads. |
| `over-limit` | The text was longer than the field's limit; the finding's `RemovedText` holds the rest. |
| `stale-answer` | The answer version used is older than `MappingOptions.staleAnswerAfter`. |

A field that carries a bank tag takes the newest answer that carries the tag (in `createdDate` order, then id order),
never a retired one, and the report records the version that filled it. The report JSON is byte-identical for the same
inputs and clock.

```csharp
using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;

AnswerBank bank = new AnswerBank(
    new InMemoryAnswerBankStore(),
    new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)));
bank.Add("mission", "Mission statement", new List<string> { "mission" }, "We help people in need.", "AF", null);

List<ReportField> fields = new List<ReportField>
{
    new ReportField("participants", "Participants served", "programs[name=Youth].monthlyParticipants", null, "sum", null, true, 0, LimitUnit.None),
    new ReportField("mission", "Mission statement", null, "mission", null, null, true, 20, LimitUnit.Words)
};
ReportTemplate template = new ReportTemplate("example", "Example Trust", fields);

string programDataJson = "{\"programs\":[{\"name\":\"Youth\",\"monthlyParticipants\":[30,40,50]}]}";
using JsonDocument data = JsonDocument.Parse(programDataJson);
MappedReport report = ReportMapper.Map(
    template,
    data.RootElement,
    bank,
    new MappingOptions(new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero))));

Console.WriteLine(report.Fields[0].Text);   // 120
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
