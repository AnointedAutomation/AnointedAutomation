# Changelog: AnointedAutomation.Concepts

## 5.4.0
One abstract class per fruit of the Spirit (#2075). Additive; `VirtueCatalog` data, `CataloguedVirtue`'s public surface and `SinVirtueMap` are unchanged.

- New `IFruitOfTheSpirit` with `VirtueId Fruit { get; }`, and abstract `FruitOfTheSpirit : MoralConcept, IFruitOfTheSpirit`. Its protected constructor takes a `VirtueId` and reads the entry from `VirtueCatalog`, so `Name`, `Restoration`, `Scripture` and `Upholds(DivineAttribute)` match `CataloguedVirtue` for the same id. `Fruit` is abstract and `[JsonIgnore]`. The shared reading lives in one internal helper used by both classes.
- New abstract `Joy`, `Peace`, `Patience`, `Kindness`, `Goodness`, `Fidelity`, `Gentleness` and `SelfControl`, each fixing `Fruit` to its own id and naming its Greek word from Galatians 5:22-23 in its XML docs. Twenty-two sealed leaves (`Thankfulness`, `Worship`, `Peacemaking`, `Contentment`, `Comfort`, `Endurance`, `Compassion`, `Forgiveness`, `Generosity`, `Hospitality`, `Righteousness`, `JustRecompense`, `Integrity`, `Trust`, `ObedienceToGod`, `CourageousFaith`, `Diligence`, `Humility`, `Repentance`, `Reverence`, `Purity`, `Wisdom`) inherit the matching fruit (folder `Reality/Morals/Virtues/Fruits/`).
- `Agape` implements `IFruitOfTheSpirit` explicitly and returns `VirtueId.Love`; `SacrificialLove` inherits it. `Love` and `SelfSeekingLove` are not fruits.
- `Creed.MoralConcepts()` and `CanonFacts` skip the fruit leaves in reflection, because the catalog entries already supply those virtues; the creed and canon content is unchanged.

## 5.3.0
Scripture-first grounding and evidence verification (#1903). Additive; existing prompts, prompt ids and public constructors are unchanged.

- New namespace `AnointedAutomation.Concepts.ScriptureGrounding` (folder `Grounding/`; the namespace is not `Grounding` because the public `AnointedAutomation.Concepts.Grounding` class already owns that name).
- `GroundingRules.All`: the ten grounding rules shipped to a model. `GroundingProfile.Current()`: `Id` (`christian-creed`), `Version`, `CreedJson` (`Creed.ToJson()`), `Rules` and `ContentHash` (lowercase hex SHA-256 of `CreedJson`, a line break and the rules joined by line breaks). `ToPrompt()` is the rules then `Creed.ToPrompt()`; `ToCorePrompt()` leaves out the moral concept and virtue tables.
- New `PromptComposer.Compose(Query, GroundingProfile)` and `FreeTextPromptComposer.Compose(FreeTextQuestion, GroundingProfile)` put the core prompt ahead of the question. New `LanguageReasoner(model, clock, profile)` and `FreeTextReasoner(model, profile)` constructors send it.
- Caller-supplied `IScriptureCorpus` (`FindEdition`, `FindVerses`), `CorpusEdition` (code, name, language, license, attribution, source URL, revision) and `CorpusVerse`. No Bible text is bundled.
- `QuoteVerifier.Verify` returns a `QuoteCheck` with the stored full text and a `QuoteStatus` (`Unknown`, `Verified`, `VerifiedPartial`, `WordingMismatch`, `VerseNotFound`, `EditionUnavailable`). It compares after NFC, whitespace collapse and curly-to-straight quotes only, and never falls back to another edition.
- `WordVerifier.Verify` keeps an original-language word only when its lemma occurs as a whole word in the cited verse. `GroundedAnswer` wraps a `FreeTextAnswer` with the profile and the checks; its `InterpretationStatus` is always `Unverified`.
- Comments corrected: a parsed `ScriptureReference` is well formed, not proven to exist.

## 5.2.0
Rejected replies no longer put model text into logs or exceptions. `InterpretationRejectedException.Reason` wording changed: it is now built only from the rejection code and a schema field name, never raw values.

- New `RejectionCode` enum (`Unknown = 0`, `EmptyReply = 1`, `MalformedJson = 2`, `WrongFields = 3`, `InvalidChoice = 4`, `InvalidNumber = 5`, `BlankField = 6`, `InvalidReference = 7`, `OutOfRange = 8`).
- New `InterpretationRejectedException(RejectionCode code, string field, string reply)` constructor and `Code`, `Field` and `Position` (`ReplyPosition`, line and byte numbers for malformed JSON) properties. `Reason` and `Message` are built only from the code and field. No inner exception is attached. The old constructor stays for outside callers and sets `Unknown`; nothing in this library uses it any more.
- `Reply` stays on the exception for deliberate local inspection; its XML comment says it may hold private text and must not be logged. `ToString()` does not include it.
- `InterpretationParser`, `FreeTextAnswerParser` and `ConscienceReplyParser` log each rejection once at Error with code, field, position, prompt id or action id, model and reply length. Validation is unchanged.

## 5.1.0
Adds the gospel to the creed, in Scripture's own words (King James Version, public domain). Additive; no existing creed content changes.

- New `Gospel.Verses`: an ordered `IReadOnlyList<GospelVerse>` of five whole verses with no paraphrase: John 1:14, 1 Corinthians 15:3-4, Ephesians 2:8-9, Romans 10:9 and John 14:6. Adding, removing or changing a verse needs an owner decision.
- New `GospelVerse` record: `Heading`, `ScriptureReference Reference` and `Text`.
- `Creed.ToJson()` gains a `gospel` array (`heading`, `reference`, `text`) directly after `god`, and `Creed.ToPrompt()` gains a `## The gospel` section directly after `## God`.
- Adds the shared `ConscienceJson` action and result contract (`ReadAction`, `WriteResult`, `ActionSchema`, `ResultSchema`) used by the conscience CLI.

## 5.0.0
Breaking changes. Implement IBehaviorNode and IConcept instead of inheriting the old abstract contracts. Call InterpretationParser.Parse and FreeTextAnswerParser.Parse statically. Omit parser arguments from both reasoners and catch InterpretationRejectedException.


Recompile callers and migrate three constructor argument groups.

- ConscienceResult groups upheld facets, violated facets, sins and scripture into a named `ConscienceEvidence` value.
- InterpretationEntry groups query key, query and answer into a named `InterpretationExchange` value.
- VirtueEntry groups Greek term, Hebrew term and note into a named `VirtueTerms` value.

The public property names and JSON output order stay unchanged. Consumers that bind JSON through constructors must migrate that binding.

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
