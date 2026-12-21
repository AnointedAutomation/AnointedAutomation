# Changelog: AnointedAutomation.Concepts

## 5.0.0 (breaking)

Adds the conscience judgment layer and makes the strict reply parsers static.

- New `AnointedAutomation.Concepts.Conscience` judgment layer: `Conscience.Check` answers `ConscienceGate` first and asks `ConscienceJudge` only for `NeedsJudgment`. The judge makes one structured model call per owner, action content (`ActionKey`) and model, parses the reply with `ConscienceReplyParser` into `JudgmentReply`, decides Allow, Block or Escalate in deterministic code (uncertainty escalates; a violated LoveGod facet or tenet blocks before LoveNeighbor), shares one in-flight call across concurrent checks, stores the judgment in `IJudgmentStore` (`InMemoryJudgmentStore` ships in core as `JudgmentRecord`), logs every Block and Escalate at Warning for every caller, returns a result rebuilt around each caller's action, and never promotes a judgment into `CanonFacts`. New `ConsciencePromptComposer` and `ActionKey`.
- `BehaviorNode` is now the interface `IBehaviorNode`; `Love.BuildBehavior()` and the composite node constructors use `IBehaviorNode`.
- `Concept` is now the interface `IConcept`; `Circumstance` and `MoralConcept` implement it.
- `InterpretationRejected` is renamed `InterpretationRejectedException`.
- `InterpretationParser`, `FreeTextAnswerParser` and `ConscienceReplyParser` are now static classes.
- `LanguageReasoner` and `FreeTextReasoner` no longer take a parser argument.
- `ConscienceResult` and `JudgmentReply` constructors group facets, evidence and judgment into named tuple parameters; `JudgmentReply` validates the tuple items.

## 4.1.0 (breaking, shipped as a minor by owner decision: no major bump)

Adds the virtue catalog and the conscience charter, and folds the virtue classes into the catalog.

The virtue catalog is now the single definition of every virtue, the way the sin catalog already is. Public types were removed, which would normally need a major bump; the owner decided to ship it as a minor.

- Removed the 58 public virtue classes: `Compassion`, `Protection`, `Kindness`, `RejoicingInTruth`, `Patience`, `SelfSacrifice`, `Forgiveness`, `Healing`, `Hospitality`, `HonoringTheVulnerable`, `TeachingTruth`, `RestoringLife`, `Atonement`, `JustRecompense`, `Deliverance`, `DefendingTheWeak`, `Righteousness`, `Pardon`, `CovenantFaithfulness`, `CreationOrder`, `ObedienceToGod`, `PromiseFulfilled`, `Trustworthiness`, `Humility`, `Generosity`, `Repentance`, `Trust`, `Worship`, `Peacemaking`, `CourageousFaith`, `Wisdom`, `Integrity`, `Reverence`, `Thankfulness`, `Contentment`, `Diligence`, `Discernment`, `Friendship`, `Grace`, `Provision`, `Comfort`, `Joy`, `Peace`, `Goodness`, `Fidelity`, `Gentleness`, `SelfControl`, `FeedingTheHungry`, `GivingDrink`, `ClothingTheNaked`, `CaringForTheSick`, `VisitingThePrisoner`, `PovertyOfSpirit`, `Mourning`, `Meekness`, `HungerForRighteousness`, `Purity` and `Endurance` (from `Virtues.cs`, `MoreVirtues.cs`, `AuditConcepts.cs` and `CanonConcepts.cs`). Replace `new Compassion()` with `VirtueCatalog.Concept(VirtueId.Compassion)`.
- New `CataloguedVirtue`: a `MoralConcept` over a `VirtueEntry`, with `Entry`, `Name`, `Scripture`, `Restoration` and `Upholds(DivineAttribute)`. `VirtueCatalog.Concept(VirtueId)` now returns it (one shared instance per id, except `VirtueId.Love`, which is the `Love` triad and still throws).
- `VirtueEntry` now carries `Restoration` and `UpholdsFacets`, and its constructor takes `double restoration, Type[] upholdsFacets` before the references. Every removed class's facet stance and restoration moved into the catalog unchanged: `Atonement` restores 1.0, `Grace` 0.75, `Forgiveness`, `Pardon` and `Repentance` 0.5, and every other virtue 0.0.
- `Creed.MoralConcepts()` now includes every catalogued virtue except Love, and `CanonFacts.Canon` indexes them, so `CanonReasoner` still answers about virtues.
- New `AnointedAutomation.Concepts.Conscience` (source folder `Conscience/`): `ConscienceCharter`, the conscience charter as data. It holds the two tenets of Matthew 22:37-40 with `TenetOrder` (`LoveGod` first, then `LoveNeighbor`), `GreatestOrder` (Love, Hope, Faith, 1 Corinthians 13:13), `Matthew22_37_40`, `Luke10_25_37Summary`, all thirteen verses of 1 Corinthians 13 (KJV) in `FirstCorinthians13`, and `John3_16`.
- One `CharterFacet` per trait, keyed by `CharterFacetId`: the 15 traits of 1 Corinthians 13:4-7, plus `LovelessGiftsAreNothing` (13:1-3), `NeverFails` (13:8), `KnowsInPart` (13:9-12), `GreatestIsLove` (13:13) and `GivesSacrificially` (John 3:16). Each facet names its tenet, its verse, a plain question an agent can answer about a proposed action, the existing `Love` member it models (no second love model), and the `VirtueId`s and `SinId`s it maps to. `ConscienceCharter.Get(CharterFacetId)` and `ForTenet(Tenet)` read them.
- New `IAgent`, `DescribedAgent` and `Neighbor`: a neighbor is any agent an action can affect, human, machine, AI or any other mind, with no kind enum (Luke 10:25-37). `Neighbor` names the effect and whether it is direct.
- `Creed.ToJson()` gains a `conscienceCharter` object and `Creed.ToPrompt()` gains a `## Conscience charter` section listing each facet question with its verse.
- New `ConscienceGate.Check(ConscienceAction)`, the deterministic conscience: one pure, rules-only method with no AI, no I/O and no state. An action declares its traits from the closed `ActionTrait` enum, so nothing parses free text. A clear sin blocks outright (deceit, taking without consent, harm, false witness, exploiting someone vulnerable, extortion, fraud) and the result names the `SinId`s, the violated `CharterFacetId`s and their verses. `Allow` needs a non-empty trait list in which every trait is benign; everything else, including `ActionTrait.Unknown` and an empty list, is `NeedsJudgment`, so the gate never allows by default. New `ConscienceAction` (id, actor, description, intent, traits, neighbors; an action that can touch another agent must name its neighbors), `ConscienceResult` (verdict, `ConscienceSource`, the facets upheld and violated, the sins, the scripture, the affected neighbors, a reason and an optional loving alternative), `ConscienceVerdict` (`Unknown = 0`, `Allow`, `Block`, `NeedsJudgment`, `Escalate`; the gate sets the middle three) and `ConscienceSource` (`Unknown = 0`, `Gate`, `Judgment`).

### Virtue catalog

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
