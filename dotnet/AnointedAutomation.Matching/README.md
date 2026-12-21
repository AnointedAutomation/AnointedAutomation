# AnointedAutomation.Matching

Jesus is King ✝️

Score fuzzy matches and identify ambiguous candidates for .NET: rune-aware normalized edit-distance similarity, a weighted multi-field scorer that explains each field's contribution, and a threshold ranker that orders ties by id and flags ambiguous candidates without merging anything. Pure, in-memory, no dependencies.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Matching.svg)](https://www.nuget.org/packages/AnointedAutomation.Matching) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Matching.svg)](https://www.nuget.org/packages/AnointedAutomation.Matching)

## Installation

```bash
dotnet add package AnointedAutomation.Matching
```

- Target framework: `net10.0`
- Dependencies: none (base class library only)

## Quick start

```csharp
using System;
using System.Collections.Generic;
using AnointedAutomation.Matching;

public sealed class Person
{
    public Person(string id, string? name, string? email)
    {
        Id = id;
        Name = name;
        Email = email;
    }

    public string Id { get; }
    public string? Name { get; }
    public string? Email { get; }
}

public static class Example
{
    public static void Main()
    {
        IReadOnlyList<MatchField<Person>> fields = new MatchField<Person>[]
        {
            new MatchField<Person>("name", 3.0, person => person.Name),
            new MatchField<Person>("email", 1.0, person => person.Email),
        };

        MatchScorer<Person> scorer = new MatchScorer<Person>(fields, person => person.Id, 0.75, 0.05, true);

        Person query = new Person("q", "Jane Smith", "jane@example.com");
        Person[] candidates = new Person[]
        {
            new Person("p1", "Jane Smyth", "jane@example.com"),
            new Person("p2", "John Doe", "john@example.com"),
        };

        MatchResult<Person> result = scorer.Rank(query, candidates);
        Console.WriteLine(result.Accepted.Count); // 1
        Console.WriteLine(result.IsAmbiguous);    // False
        if (result.Best != null)
        {
            Console.WriteLine(result.Best.Id);    // p1
        }
    }
}
```

`StringSimilarity.NormalizedSimilarity("kitten", "sitting", false)` returns about 0.571: the distance of 3 divided by the longer rune count of 7, subtracted from 1.0.

## API overview

Namespace: `AnointedAutomation.Matching`.

| Type | Kind | Purpose |
|---|---|---|
| `StringSimilarity` | static class | `LevenshteinDistance(a, b, ignoreCase)` and `NormalizedSimilarity(a, b, ignoreCase)` over runes after NFC normalization. |
| `MatchField<T>` | sealed class | A named field: `Name`, `Weight` (finite, greater than 0) and `Selector` (returns `string?`; null means missing). |
| `FieldContribution` | sealed class | One field's part: `FieldName`, `Weight`, `Missing`, `Similarity` and `WeightedContribution`. |
| `MatchCandidate<T>` | sealed class | One scored record: `Record`, `Id`, `Score` and `Contributions` in field order. |
| `MatchResult<T>` | sealed class | `Accepted` (rank order), `All` (input order), `IsAmbiguous` and `Best`. |
| `MatchScorer<T>` | sealed class | `Score(query, candidate)` and `Rank(query, candidates)` with a threshold, an ambiguity margin and a case flag. |

## Behavior

- **Normalization and case.** Both strings are normalized to Unicode Form C before comparison. Each string is read as Unicode scalar values, so a surrogate pair counts as one rune. With `ignoreCase: true` each rune is compared as `Rune.ToUpperInvariant`, which is deterministic across machines; with `ignoreCase: false` characters compare exactly.
- **Distance and similarity.** The distance is Levenshtein over runes, computed with two rows of dynamic programming (O(n*m) time, O(min(n, m)) memory). Similarity is `1.0 - distance / max(runeCountA, runeCountB)`. Two empty strings are similar at 1.0; one empty and one non-empty string at 0.0; identical strings at 1.0. Scores are `double` in [0, 1].
- **Field weights and missing fields.** A field whose selector returns null on either side is missing. It is left out of both the weighted sum and the denominator, so the other fields keep the full weight. When every field is missing, the candidate score is `null` and the candidate is never accepted, even when the threshold is 0.
- **Contributions.** `WeightedContribution` is `similarity * weight / sum of non-missing weights`, and the candidate score is the sum of those contributions. A missing field reports `Missing = true` and null similarity and contribution.
- **Ranking.** `Rank` scores every candidate once. Accepted candidates have a non-null score at or above the threshold. They are ordered by score descending, then by id ascending with `StringComparer.Ordinal`. `All` keeps every candidate in input order. When at least two candidates are accepted and `top1.Score - top2.Score <= ambiguityMargin`, `IsAmbiguous` is true and `Best` is null. Otherwise `Best` is the highest-ranked accepted candidate, or null when nothing was accepted. Nothing is merged or changed.

## Failure behavior

Invalid input fails fast; there are no defaults, fallbacks or silent repairs.

| Exception | When |
|---|---|
| `ArgumentNullException` | `StringSimilarity` gets a null `a` or `b`; `MatchField` gets a null `name` or `selector`; `MatchScorer` gets null `fields` or `idSelector`, a null field entry, a null `query`, a null `candidate` or a null `candidates` sequence (or a null entry in it); `MatchCandidate` or `FieldContribution` gets a null name, id or list; `MatchResult` gets a null list. |
| `ArgumentException` | A field name is empty or white space; `MatchScorer` gets an empty `fields` list or two fields with the same ordinal name; a candidate id is empty or white space, repeats in one `Rank` call, or the id selector returns null; `FieldContribution` gets a missing flag that disagrees with its values; `MatchResult` gets `isAmbiguous: true` with a non-null `Best`. |
| `ArgumentOutOfRangeException` | A weight is NaN, infinite or 0 or less; `threshold` or `ambiguityMargin` is NaN, infinite or outside [0, 1]; a candidate score is NaN, infinite or outside [0, 1]; a similarity is NaN, infinite or outside [0, 1]. |

## Release notes

### 1.0.0

- `StringSimilarity.LevenshteinDistance` and `NormalizedSimilarity` compare Unicode runes after NFC normalization, with optional invariant upper-case comparison.
- `MatchField<T>`, `FieldContribution`, `MatchCandidate<T>`, `MatchResult<T>` and `MatchScorer<T>` score weighted multi-field candidates, explain each field's contribution, apply a threshold, order ties by id and flag ambiguous top pairs without merging.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.
