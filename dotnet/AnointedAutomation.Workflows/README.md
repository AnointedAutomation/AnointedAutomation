# AnointedAutomation.Workflows
Jesus is King ✝️

An offline immutable dependency graph of workflow steps that reports ready, running, succeeded, failed and blocked steps one event at a time. The library never runs a step.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.Workflows`.

## Installation

```bash
dotnet add package AnointedAutomation.Workflows
```

- Target framework: `net10.0`
- Dependencies: `AnointedAutomation.Algorithms` (stable topological order), `AnointedAutomation.StateMachines` (step status transitions)

## Quick start

```csharp
using System;
using System.Collections.Generic;
using AnointedAutomation.Workflows;

WorkflowGraph graph = WorkflowGraph.Create(new List<WorkflowStep>
{
    new WorkflowStep("fetch", Array.Empty<string>()),
    new WorkflowStep("parse", new string[] { "fetch" }),
    new WorkflowStep("save", new string[] { "fetch" })
});

WorkflowSnapshot snapshot = graph.CreateSnapshot();

foreach (string ready in graph.GetReadySteps(snapshot))
{
    Console.WriteLine("Ready: " + ready);
}

snapshot = graph.Apply(snapshot, "fetch", StepEvent.Start);
snapshot = graph.Apply(snapshot, "fetch", StepEvent.Succeed);

foreach (string ready in graph.GetReadySteps(snapshot))
{
    Console.WriteLine("Ready: " + ready);
}
```

`GetReadySteps` returns Pending steps whose prerequisites are all Succeeded, in stable topological order. `Create` checks the whole definition before a snapshot exists and rejects duplicate identifiers, unknown prerequisites and cycles.

## API overview

Namespace: `AnointedAutomation.Workflows`.

| Type | Kind | Purpose |
|---|---|---|
| `WorkflowStep` | sealed class | One step: its unique `Id` and the `Prerequisites` identifiers it depends on, in declaration order. |
| `StepStatus` | enum | The step status: `Pending`, `Running`, `Succeeded`, `Failed` or `Blocked`. |
| `StepEvent` | enum | The event that advances a step: `Start`, `Succeed`, `Fail` or `Block`. `Block` is internal use only; callers cannot apply it. |
| `WorkflowGraph` | sealed class | The immutable dependency graph: `Create`, `StepIds`, `CreateSnapshot`, `GetReadySteps`, `Apply` and `IsFinished`. |
| `WorkflowSnapshot` | sealed class | An immutable status map with `Statuses` and `StatusOf(stepId)`. |
| `WorkflowProblem` | sealed class | One definition problem: `Code` (`duplicate-id`, `unknown-prerequisite` or `cycle`) and `StepIds`. |
| `WorkflowDefinitionException` | sealed class | Thrown by `WorkflowGraph.Create` with every `Problems` entry when the definition is invalid. |
| `WorkflowTransitionException` | sealed class | Thrown by `Apply` with `StepId`, `CurrentStatus` and `StepEvent` when the step does not accept the event. |

## WorkflowGraph

- `Create(steps)` validates the whole definition and returns a graph whose `StepIds` are in stable topological order: prerequisites before dependents, ties in declaration order.
- `CreateSnapshot()` returns a snapshot with every step `Pending`.
- `GetReadySteps(snapshot)` returns Pending steps whose prerequisites are all `Succeeded`, in topological order.
- `Apply(snapshot, stepId, stepEvent)` returns a new snapshot:
  - `Pending` + `Start` -> `Running`, only when every prerequisite is `Succeeded`;
  - `Running` + `Succeed` -> `Succeeded`;
  - `Running` + `Fail` -> `Failed`, and every transitive dependent that is still `Pending` becomes `Blocked` in the same call; independent branches stay runnable.
- `IsFinished(snapshot)` is true when no step is `Pending` or `Running`.

## Failure behavior

- `WorkflowGraph.Create(null)` throws `ArgumentNullException`. A null step in the list throws `ArgumentException`.
- `WorkflowStep` throws `ArgumentNullException` for null prerequisites and `ArgumentException` for a null, empty or white space identifier or prerequisite.
- An invalid definition throws `WorkflowDefinitionException` listing every problem and its step identifiers. Problem codes are `duplicate-id`, `unknown-prerequisite` and `cycle`.
- An event the step does not accept in its current status, or `Start` before every prerequisite is `Succeeded`, throws `WorkflowTransitionException` with the step identifier, current status and event.
- `Apply` with `StepEvent.Block`, an unknown step identifier, or a snapshot whose step identifiers differ from the graph throws `ArgumentException`.
- `StatusOf` with an unknown step identifier throws `ArgumentException`.
- An existing snapshot is never changed; `Apply` returns a new snapshot.

## Release notes

### 1.0.0

First release. Includes `WorkflowStep`, `StepStatus`, `StepEvent`, `WorkflowGraph`, `WorkflowSnapshot`, `WorkflowProblem`, `WorkflowDefinitionException` and `WorkflowTransitionException`.

## License

MIT. See the repository's LICENSE. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.Workflows
