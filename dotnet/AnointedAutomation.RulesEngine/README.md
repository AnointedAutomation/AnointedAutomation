# AnointedAutomation.RulesEngine

Jesus is King ✝️

Evaluate typed rule expressions against a supplied fact set for .NET with no dependencies: comparisons, AND, OR, NOT and null checks over `string`, `bool`, `long`, `decimal` and `DateTimeOffset` facts, a three-valued decision (True, False, Indeterminate), the ids of the expressions evaluated in order, and precise `missing-fact`, `null-fact` and `type-mismatch` problems. Rules are data, never code: the library never executes a delegate, a script or a reflection call.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.RulesEngine.svg)](https://www.nuget.org/packages/AnointedAutomation.RulesEngine) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.RulesEngine.svg)](https://www.nuget.org/packages/AnointedAutomation.RulesEngine)

## Installation

```bash
dotnet add package AnointedAutomation.RulesEngine
```

- Target framework: `net10.0`
- Dependencies: none

## Quick start

```csharp
using System;
using System.Collections.Generic;
using AnointedAutomation.RulesEngine;

Dictionary<string, object?> facts = new Dictionary<string, object?>
{
    { "age", 30L },
    { "country", "US" },
    { "renewalDate", new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero) },
};

Rule rule = new Rule(
    "adult-in-us",
    new AllOf(
        "both",
        new RuleExpression[]
        {
            new Comparison("adult", "age", ComparisonOperator.GreaterThanOrEqual, 18L),
            new Comparison("us", "country", ComparisonOperator.Equal, "US"),
        }));

RuleResult result = RuleEvaluator.Evaluate(rule, new FactSet(facts));

Console.WriteLine(result.Decision);                     // True
Console.WriteLine(result.EvaluatedExpressionIds.Count); // 3: both, adult, us
```

The decision is three-valued. A comparison whose fact is missing, null or of another type is `Indeterminate` with a
problem instead of silently passing or failing, and an unknown fact is never coerced to false. The boolean operators
short-circuit: the first child that decides an `AllOf` false, or an `AnyOf` true, stops the evaluation, so the children
after it never run and never appear in `EvaluatedExpressionIds`. `AllOf` keeps looking for a false past an
indeterminate child, `AnyOf` keeps looking for a true, and `Not` swaps true and false but keeps indeterminate.

`NullCheck` is the only expression that tests for an explicit null: a fact that is present and null is true, present
and not null is false, and absent is indeterminate with a `missing-fact` problem.

## API overview

Namespace: `AnointedAutomation.RulesEngine`.

| Type | Kind | Purpose |
|---|---|---|
| `FactSet` | sealed class | Ordinal-keyed copy of the caller's facts: `TryGet(name, out value)`. |
| `RuleExpression` | abstract class | One node of a condition tree, with the caller-assigned `string Id`. |
| `Comparison` | sealed class | `Comparison(id, factName, op, value)` compares one fact with one value. |
| `ComparisonOperator` | enum | `Equal`, `NotEqual`, `LessThan`, `LessThanOrEqual`, `GreaterThan`, `GreaterThanOrEqual`. |
| `AllOf` | sealed class | Conjunction over at least one child; the first false child stops the evaluation. |
| `AnyOf` | sealed class | Disjunction over at least one child; the first true child stops the evaluation. |
| `Not` | sealed class | Negation of one child; keeps indeterminate. |
| `NullCheck` | sealed class | `NullCheck(id, factName)`: the only expression that tests for an explicit null. |
| `Rule` | sealed class | An id and a condition; the constructor rejects a duplicate expression id by name. |
| `RuleEvaluator` | static class | `Evaluate(rule, facts)` and `EvaluateAll(rules, facts)` in input order. |
| `RuleResult` | sealed class | `RuleId`, `Decision`, `EvaluatedExpressionIds` in evaluation order, `Problems`. |
| `RuleDecision` | enum | `True`, `False`, `Indeterminate`. |
| `RuleProblem` | sealed class | `ExpressionId`, `FactName`, `Code` and `Message`. |

Supported value types are `string`, `bool`, `long`, `decimal` and `DateTimeOffset`; an `int` fact or value is widened
to `long`, strings compare ordinal, and money stays in `decimal`. A `double` or `float` value is refused when the
comparison is built and is reported as `type-mismatch` when it turns up in the facts.

## Failure behavior

Programming errors throw at the public boundary; problems in the caller's data are returned as findings and are never
thrown. There are no fallback values: a value the caller did not give is unknown (`null`), never 0 or an invented
default.

| Exception | When |
|---|---|
| `ArgumentNullException` | `FactSet`, `Rule`, `Comparison`, `AllOf`, `AnyOf`, `Not` or `NullCheck` gets a null argument, or `RuleEvaluator.Evaluate` gets a null rule or fact set. |
| `ArgumentException` | An expression id is empty; `Comparison` gets an undefined operator, a `double`, a `float` or another unsupported value type, or an ordering operator on a `bool`; `AllOf` or `AnyOf` gets no children or a null child; a `Rule` uses the same expression id twice (the message names the duplicate). |

A problem in the facts is a `RuleProblem` on the result, with the expression id and fact name that failed:

| Code | Meaning |
|---|---|
| `missing-fact` | The fact set has no value under that name. |
| `null-fact` | The fact is present with an explicit null value. |
| `type-mismatch` | The fact's type does not match the comparison value's type (a `double` fact lands here). |

Every expression the evaluation reached appears in `EvaluatedExpressionIds` in evaluation order; a child skipped by a
short-circuit does not appear. The same rule over the same facts always produces an equal result.

## Release notes

### 1.0.0

- `FactSet` copies the caller's facts under ordinal keys; `TryGet(name, out value)` distinguishes a missing fact from
  a present null with its return value.
- The expression tree is `Comparison`, `AllOf`, `AnyOf`, `Not` and `NullCheck`, each with a caller id that must be
  unique within its `Rule`.
- `RuleEvaluator.Evaluate` and `EvaluateAll` return a `RuleResult` with the three-valued `RuleDecision`, the evaluated
  expression ids in evaluation order and the `RuleProblem` findings (`missing-fact`, `null-fact`, `type-mismatch`).
- Three-valued logic with short-circuit: `AllOf` stops at the first false, `AnyOf` at the first true, `Not` keeps
  indeterminate, and a comparison against a missing, null or mistyped fact is indeterminate with a problem.
- Pure, synchronous and in memory: no I/O, no clock, no static mutable state, no reflection, no third-party
  dependency, and no code execution beyond the expression tree.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
