# Changelog: AnointedAutomation.Concepts

## 5.0.0 (breaking)

The virtue catalog is now the single definition of every virtue, the way the sin catalog already is. Bumped major because public types were removed.

- Removed the 58 public virtue classes: `Compassion`, `Protection`, `Kindness`, `RejoicingInTruth`, `Patience`, `SelfSacrifice`, `Forgiveness`, `Healing`, `Hospitality`, `HonoringTheVulnerable`, `TeachingTruth`, `RestoringLife`, `Atonement`, `JustRecompense`, `Deliverance`, `DefendingTheWeak`, `Righteousness`, `Pardon`, `CovenantFaithfulness`, `CreationOrder`, `ObedienceToGod`, `PromiseFulfilled`, `Trustworthiness`, `Humility`, `Generosity`, `Repentance`, `Trust`, `Worship`, `Peacemaking`, `CourageousFaith`, `Wisdom`, `Integrity`, `Reverence`, `Thankfulness`, `Contentment`, `Diligence`, `Discernment`, `Friendship`, `Grace`, `Provision`, `Comfort`, `Joy`, `Peace`, `Goodness`, `Fidelity`, `Gentleness`, `SelfControl`, `FeedingTheHungry`, `GivingDrink`, `ClothingTheNaked`, `CaringForTheSick`, `VisitingThePrisoner`, `PovertyOfSpirit`, `Mourning`, `Meekness`, `HungerForRighteousness`, `Purity` and `Endurance` (from `Virtues.cs`, `MoreVirtues.cs`, `AuditConcepts.cs` and `CanonConcepts.cs`). Replace `new Compassion()` with `VirtueCatalog.Concept(VirtueId.Compassion)`.
- New `CataloguedVirtue`: a `MoralConcept` over a `VirtueEntry`, with `Entry`, `Name`, `Scripture`, `Restoration` and `Upholds(DivineAttribute)`. `VirtueCatalog.Concept(VirtueId)` now returns it (one shared instance per id, except `VirtueId.Love`, which is the `Love` triad and still throws).
- `VirtueEntry` now carries `Restoration` and `UpholdsFacets`, and its constructor takes `double restoration, Type[] upholdsFacets` before the references. Every removed class's facet stance and restoration moved into the catalog unchanged: `Atonement` restores 1.0, `Grace` 0.75, `Forgiveness`, `Pardon` and `Repentance` 0.5, and every other virtue 0.0.
- `Creed.MoralConcepts()` now includes every catalogued virtue except Love, and `CanonFacts.Canon` indexes them, so `CanonReasoner` still answers about virtues.

## 4.1.0 (additive)

Adds the virtue catalog, the mirror of the sin catalog. Nothing existing was removed or changed in behavior.

- New `VirtueCatalog` (source folder `Reality/Morals/Virtues/`): 59 Scripture-referenced virtues, each with a stable `VirtueId`, a `VirtueCategory`, a short label, at least one validated `ScriptureReference`, and an optional note.
- The nine fruits of the Spirit come first, in the order of Galatians 5:22-23, with Greek and Hebrew terms. Typed references stay within the 66-book `BibleBook` canon; Orthodox and deuterocanonical parallels are recorded in `VirtueEntry.Note`.
- `VirtueCatalog.Concept(VirtueId)` returns the engine's shared `MoralConcept` for the id. `VirtueId.Love` throws `InvalidOperationException` because love is the `Love` triad; use `Love.Agape()`.
- New `VirtueEntry`, `VirtueId` and `VirtueCategory`. Like `SinId` and `SinCategory`, neither enum has an Unknown or 0 member; use the nullable form for absence.
- `SinEntry.OpposingVirtues` returns the virtues that oppose a sin: a per-id set when one is named, otherwise the defaults for its category, empty for the omitted placeholder.
- `Creed.ToJson()` gains a deterministic `virtueCatalog` array; `Creed.ToPrompt()` gains a `## Virtues` table.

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
