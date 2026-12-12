# AnointedAutomation.GrantKit
Jesus is King ✝️

Reusable grant answers for .NET, with no runtime dependencies. `AnswerBank` keeps answers to common grant questions
(mission, need, outcomes, evaluation, sustainability, board) as numbered versions with an author label, a date, a word
count and a free-text note of where the wording was used. Every answer carries case-insensitive topic tags, so a team
can search by tag, rename a tag, merge two tags, pin an earlier wording with a rollback, and retire an answer without
losing its history. The whole bank imports and exports as schema-versioned JSON, byte for byte the same on every run.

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

## JSON

`AnswerBankJson.Export` returns the bank's JSON and `AnswerBankJson.Import` reads it into an empty store. The schema is
fixed: `schemaVersion` 1, then `answers[]` with `id`, `title`, `tags`, `latestVersion`, `retired` and `versions[]`
(`version`, `text`, `authorLabel`, `createdAt`, `wordCount`, `usedForNote`). A version carries its word count, and an
import recomputes it and refuses a file whose count does not match the text, so a hand-edited file cannot pass as valid.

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
