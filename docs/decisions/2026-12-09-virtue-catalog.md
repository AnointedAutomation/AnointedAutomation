# Owner decision: issue #518 virtue catalog

Date: 2026-12-09
Issue: AnointedAutomation/AnointedAutomation#518
Branch: `freebuff/issue-518`

This records the two owner rulings the review of this branch required: approval of the catalog plan before the
content was written, and the ruling on folding the existing virtue classes into the catalog.

## Plan approval

Approved: the plan recorded on issue #518, implemented on this branch.

- `VirtueCatalog` mirrors `SinCatalog`: `VirtueId`, `VirtueCategory`, `VirtueEntry` with validated
  `ScriptureReference` values, and precomputed lookups.
- 37 virtues. The nine fruit of the Spirit (Galatians 5:22-23) come first, in Paul's order, under
  `VirtueCategory.FruitOfTheSpirit`: Love, Joy, Peace, Patience, Kindness, Goodness, Faithfulness, Gentleness,
  SelfControl. The 28 existing virtues follow.
- Each entry carries the Greek (New Testament) and Hebrew (Old Testament) terms it is reasoned from and a note
  explaining the NASB English label.
- Every catalogued sin names at least one opposing virtue. A sin with its own authored opposition keeps it; every
  other sin answers through its `SinCategory`. Every category has an opposition, and a test proves every
  non-omitted sin resolves to at least one virtue. The omitted placeholder has none.
- `Creed.ToJson()` and `Creed.ToPrompt()` export the whole catalog.

## Fold ruling (open question a): keep catalog-backed facades

Ruling: the 30 classes in `Reality/Morals/Virtues.cs` and `Reality/Morals/MoreVirtues.cs` stay as thin,
catalog-backed facades. They are not removed in this change.

Reasons:

- Removing them is a breaking public API change, and issue #518 also requires existing tests to pass unchanged.
  The existing suite constructs these types directly (`new Compassion()`, `new SelfSacrifice()`, ...), as do
  consumers, so deletion would require changing those callers and a major version bump that the issue does not ask
  for.
- The catalog is still the single source of virtue metadata: each class reads `Name` and `Scripture` from its
  `VirtueCatalog` entry and keeps only its behavior (`Upholds`). There is no second copy of the Scripture, category,
  Greek or Hebrew data, so the parallel path the issue rules out does not exist.
- `VirtueCatalog.Concept(VirtueId)` returns the class where one exists and a `CataloguedVirtue` otherwise, so
  callers can move to `VirtueId` without losing the richer concept behavior.

If the classes are removed later, that is a separate breaking change with its own major version bump; the catalog
already contains everything needed for it.
