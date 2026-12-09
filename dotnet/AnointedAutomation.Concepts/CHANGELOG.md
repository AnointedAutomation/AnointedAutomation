# Changelog: AnointedAutomation.Concepts

## Unreleased

- Virtue catalog (additive): `VirtueCatalog` holds 37 Scriptural virtues with a stable `VirtueId`, a `VirtueCategory` and validated `ScriptureReference` values, reasoned from the Greek and Hebrew with the NASB English label. The nine fruit of the Spirit (Galatians 5:22-23) are the first category, in Paul's order.
- Every catalogued sin names at least one opposing virtue through `VirtueCatalog.Opposing(SinId)`: a sin with its own listed opposition uses it, every other sin answers through its `SinCategory`, and `VirtueCatalog.SinsOpposing(VirtueId)` returns the inverse. The omitted placeholder has none.
- `VirtueCatalog.Concept(VirtueId)` returns a `MoralConcept`: the existing hand-written virtue class where one exists, otherwise a `CataloguedVirtue`. The 30 existing virtue classes now read `Name` and `Scripture` from their catalog entry, so metadata has one source; their behavior is unchanged. Per the owner decision of 2026-12-09 (`docs/decisions/2026-12-09-virtue-catalog.md`), they stay as catalog-backed facades instead of being removed, which would be a separate breaking change. `Patience` and `Kindness` now cite Galatians 5:22-23 as their first reference (the fruit of the Spirit) instead of 1 Corinthians 13:4.
- `Creed.ToJson()` adds a `virtues` array and `Creed.ToPrompt()` adds a virtue table; existing fields and the moral concept section are unchanged.

## 4.0.0 (breaking)

Compiled with nullable reference types enabled (nullable was disabled before). The public API is now annotated, so consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors.

- `Love`, `Agape`, `SacrificialLove`, `SelfSeekingLove`: `Lover` and `Beloved` are `string?`, and the constructors and `Love.Agape(...)` take `string? lover, string? beloved` (a love built without names is not instantiated, see `Exists()`). `Bond.Third` is `string?`, and `Bond.IsCondilectio` takes `string?`.
- `LoveAction`: `Deed`, `Virtue`, `Reference` and `Exhortation` are `string?` (the parameterless constructor leaves them unset), and the constructor's `exhortation` is `string?`. `BehaviorResult.Action` is `LoveAction?`, and `BehaviorResult(bool, LoveAction?)` and `BehaviorResult.Succeed(LoveAction?)` accept null. `Situation.Description` is `string?`.
- `Circumstance`, `Proposition` and `ScriptureReference` override `Equals(object?)`.
- `IInterpretationStore.Find` and `FindByQuery` return `Task<InterpretationEntry?>` (null when absent); implementers must change their signatures. `HybridResult.Entry` is `InterpretationEntry?` (null exactly when the answer is not language-derived).
- `CanonFacts.TryGetFact`, `TryGetConcept` and `TryGetAttribute`, and `SinCatalog.TryGet`, return `[NotNullWhen(true)] out T?`. Callers that declared the out variable non-nullable now get a warning; declare it `T?`.
- `InterpretationRejected(string reason, string reply, Exception? inner)`.
- New `SinEntry.RequiredCategory`: the category of a witnessable entry, throwing `InvalidOperationException` for the omitted placeholder (instead of reading `Category.Value` on a null).
- `Creed` throws `InvalidOperationException` if the assembly has no version or an agape property has no value, and reflection-created instances that come back null throw instead of passing null on. Neither happens with the shipped types.
