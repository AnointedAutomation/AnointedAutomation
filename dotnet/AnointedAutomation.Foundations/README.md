# AnointedAutomation.Foundations

Jesus is King ✝️

Theoretical foundations library for .NET: a versioned theory catalog (physics, math, statistics, ecology, economics, game theory, epistemology), assumptions with a grounding ledger that returns a three-valued verdict, and predictions with an expected observation and a refuting observation.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Foundations.svg)](https://www.nuget.org/packages/AnointedAutomation.Foundations) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Foundations.svg)](https://www.nuget.org/packages/AnointedAutomation.Foundations)

## Installation

```bash
dotnet add package AnointedAutomation.Foundations
```

- Target framework: `net10.0`
- Dependencies: none

## Quick start

```csharp
using AnointedAutomation.Foundations;

Theory? theory = null;
TheoryCatalog.TryFind("keplers-laws-newtonian-gravity", out theory);
Assumption assumption = new Assumption(
    "two-body-gravity",
    "Two body systems are governed by Newtonian gravity.",
    new string[] { "keplers-laws-newtonian-gravity" },
    "physics");
GroundingLedger ledger = new GroundingLedger();
Grounding grounding = ledger.Ground(assumption);
// grounding.Verdict is Grounded, Contradicted or Ungrounded, with the derivation.

Prediction prediction = new Prediction(
    "red-widget",
    "A red widget is expected.",
    "red",
    "blue");
// prediction.Check("red") is Predicted; prediction.Check("blue") is Refuted.
```

## Public contract

- `Theory` is a record: Id, Name, Statement, Domain, Sources, BoundaryConditions, Falsifier, Evidence, and the optional Obligation and NotApplicableWhen for testing methods.
- `TheoryCatalog` is the curated, versioned set of theories and laws; query it by id, domain and keyword.
- `Assumption` records one assumption and links it to theory ids.
- `GroundingLedger.Ground` resolves the links against the catalog and checks the domain against the linked theories' domains; the verdict is `Grounded`, `Contradicted` or `Ungrounded`, with the derivation steps.
- `Prediction` records the expected observation and the refuting observation before a test runs; `Check` compares an observed value with them.
- `Evidence` is the Evidence level: Proven, Empirical, Approximation, Folklore, DesignTool.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
