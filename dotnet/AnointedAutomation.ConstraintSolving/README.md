# AnointedAutomation.ConstraintSolving

Jesus is King ✝️

A finite-domain branch-and-bound solver for small integer models with linear constraints and one objective. It is pure C# with no dependencies.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.ConstraintSolving.svg)](https://www.nuget.org/packages/AnointedAutomation.ConstraintSolving) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.ConstraintSolving.svg)](https://www.nuget.org/packages/AnointedAutomation.ConstraintSolving)

## Installation

```bash
dotnet add package AnointedAutomation.ConstraintSolving
```

- Target framework: `net10.0`
- Dependencies: none

## Public contract

- `ConstraintModel.AddVariable(string name, long lower, long upper)` adds a bounded integer variable and returns its `IntVariable`. Bounds are inclusive.
- `ConstraintModel.AddConstraint(string name, LinearExpression expression, Relation relation, long rightHandSide)` adds a linear constraint with relation `LessOrEqual`, `Equal` or `GreaterOrEqual`.
- `ConstraintModel.SetObjective(LinearExpression expression, ObjectiveSense sense)` sets the single objective with sense `Minimize` or `Maximize`. A second call throws `InvalidOperationException`.
- `ConstraintModel.Solve(SolverLimits limits, TimeProvider timeProvider, CancellationToken cancellationToken)` runs the search to completion. It returns status `Optimal` or `Infeasible` with stop reason `Completed`.

`SolveResult` carries `Status`, `StopReason`, `Assignment` (null for `Infeasible` and `Unknown`), `ObjectiveValue` and `NodesExplored`.

The search uses depth-first branch and bound. Bounds propagation runs on every linear constraint until no domain changes. Variable choice is the smallest current domain, with ties by insertion order. Values are tried in ascending order. An incumbent is replaced only on strict improvement, so tied optima return the first optimum found. After an incumbent exists, the objective bound prunes branches that cannot improve it. Memory use is one domain array per search depth, with no stored solution list. Worst-case time is exponential in the number of variables.

## Failure behavior

- `AddVariable` throws `ArgumentException` when the name is null, empty or whitespace, when the name is already used, or when `lower` is greater than `upper`.
- `AddConstraint` throws `ArgumentException` when the name is null, empty, whitespace or already used, when the expression is null or empty, when a variable belongs to another model, or when the expression minimum or maximum over the variable bounds falls outside the `long` range. It throws `ArgumentNullException` when the expression is null.
- `SetObjective` throws `InvalidOperationException` when an objective is already set. It throws `ArgumentNullException` when the expression is null and `ArgumentException` when a variable belongs to another model or the expression range overflows `long`.
- `LinearExpression` throws `ArgumentNullException` when the term list is null and `ArgumentException` when a term has a null variable or a variable appears more than once.
- `Solve` throws `ArgumentNullException` when `limits` or `timeProvider` is null and `InvalidOperationException` when no objective is set.

## Usage example

```csharp
using System;
using System.Threading;
using AnointedAutomation.ConstraintSolving;

ConstraintModel model = new ConstraintModel();
IntVariable x = model.AddVariable("x", 0, 10);
IntVariable y = model.AddVariable("y", 0, 10);

LinearExpression resourceOne = new LinearExpression(new (long, IntVariable)[] { (2L, x), (3L, y) }, 0);
LinearExpression resourceTwo = new LinearExpression(new (long, IntVariable)[] { (1L, x), (1L, y) }, 0);
model.AddConstraint("resourceOne", resourceOne, Relation.LessOrEqual, 12);
model.AddConstraint("resourceTwo", resourceTwo, Relation.LessOrEqual, 5);
model.SetObjective(new LinearExpression(new (long, IntVariable)[] { (5L, x), (4L, y) }, 0), ObjectiveSense.Maximize);

SolveResult result = model.Solve(new SolverLimits(100000, null), TimeProvider.System, CancellationToken.None);

Console.WriteLine(result.Status);
Console.WriteLine(result.ObjectiveValue);
foreach (string name in result.Assignment.Keys)
{
    Console.WriteLine($"{name} = {result.Assignment[name]}");
}
```
