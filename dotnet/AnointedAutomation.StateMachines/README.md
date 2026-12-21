# AnointedAutomation.StateMachines

Jesus is King ✝️

Define states, triggers, guarded transitions and terminal states once, then ask `Fire(currentState, trigger)` for an explicit result. The library never stores or advances state itself. Pure, in-memory, no I/O and no clock reads.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.StateMachines.svg)](https://www.nuget.org/packages/AnointedAutomation.StateMachines) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.StateMachines.svg)](https://www.nuget.org/packages/AnointedAutomation.StateMachines)

## Installation

```bash
dotnet add package AnointedAutomation.StateMachines
```

- Target framework: `net10.0`
- Dependencies: AnointedAutomation.Logging

## Quick start

```csharp
using System;
using AnointedAutomation.StateMachines;

bool keyInLock = true;

StateMachineDefinition<string, string> door = new StateMachineBuilder<string, string>()
    .AddState("Closed", false)
    .AddState("Open", false)
    .AddState("Locked", true)
    .AddTransition("open", "Closed", "Open", "Open")
    .AddTransition("close", "Open", "Close", "Closed")
    .AddTransition("lock", "Closed", "Lock", "Locked", (state, trigger) => keyInLock)
    .Build();

TransitionResult<string, string> opened = door.Fire("Closed", "Open");
Console.WriteLine(opened.Outcome);        // Accepted
Console.WriteLine(opened.ResultingState); // Open

TransitionResult<string, string> locked = door.Fire("Closed", "Lock");
Console.WriteLine(locked.Outcome);        // Accepted
Console.WriteLine(locked.ResultingState); // Locked

TransitionResult<string, string> afterLock = door.Fire("Locked", "Open");
Console.WriteLine(afterLock.Outcome);     // TerminalState
```

The door has three states: `Closed`, `Open` and the terminal `Locked`. The `lock` transition has a guard that reads `keyInLock`; when the guard returns false the outcome is `GuardRejected` and the state stays `Closed`. Firing any trigger in `Locked` returns `TerminalState` and leaves the state unchanged. The caller keeps `ResultingState` when the outcome is `Accepted`.

## API overview

Namespace: `AnointedAutomation.StateMachines`.

| Type | Kind | Purpose |
|---|---|---|
| `StateMachineBuilder<TState, TTrigger>` | sealed class | `AddState(state, isTerminal)`, `AddTransition(transitionId, source, trigger, target)`, the guarded `AddTransition(..., guard)` overload and `Build()`. |
| `StateMachineDefinition<TState, TTrigger>` | sealed class | The immutable definition: `States`, `IsTerminal(state)` and `Fire(current, trigger)`. |
| `TransitionResult<TState, TTrigger>` | sealed class | One fired trigger: `PreviousState`, `ResultingState`, `Trigger`, `Outcome`, `TransitionId` (null when no transition matched) and `GuardException`. |
| `TransitionOutcome` | enum | `Accepted`, `Unhandled`, `GuardRejected`, `GuardFailed`, `TerminalState`. |
| `StateMachineDefinitionException` | sealed class | Thrown by `Build()` with `Problems`, every problem found in one pass. |
| `DefinitionProblem` | sealed class | One problem: `Code`, `TransitionId` (empty when not tied to a transition) and `Message`. |

What `Fire` does:

- A state that was never added throws `ArgumentException`.
- A terminal state returns `TerminalState` with the state unchanged.
- No transition for the source state and trigger returns `Unhandled` with the state unchanged and `TransitionId` null.
- A guard that returns false returns `GuardRejected` with the state unchanged.
- A guard that throws is caught, logged at Warning with the transition id, state and trigger, and returned as `GuardFailed` with the exception in `GuardException` and the state unchanged.
- Otherwise the transition is `Accepted` and `ResultingState` is the target; a self-transition returns `Accepted` with `ResultingState` equal to `PreviousState`.

Definition problems reported by `Build()`:

| Code | Meaning |
|---|---|
| `no-states` | No state was added. |
| `duplicate-state` | A state was added more than once. |
| `duplicate-transition-id` | A transition id is used more than once. |
| `unknown-source` | The source state of a transition was not added. |
| `unknown-target` | The target state of a transition was not added. |
| `ambiguous-transition` | Two transitions share the same source state and trigger. |
| `terminal-source` | A transition leaves a terminal state. |

## Failure behavior

Caller programming errors fail fast at the public boundary; problems in the definition are collected and reported together.

| Exception | When |
|---|---|
| `ArgumentNullException` | A state, trigger, transition id, guard or transition result argument is null. |
| `ArgumentException` | A transition id is empty or whitespace; `Fire` or `IsTerminal` gets a state that was never added. |
| `StateMachineDefinitionException` | `Build()` finds one or more definition problems; `Problems` lists every one and the message lists each code and transition id. |

A guard exception is never thrown out of `Fire`: it is logged at Warning and returned as `GuardFailed` with the exception attached. A value the caller did not give is never invented: there are no defaults, no fallbacks and no clock reads.

## Release notes

### 1.0.0

- `StateMachineBuilder<TState, TTrigger>` collects states (with a terminal flag) and transitions (with an optional guard) and builds an immutable `StateMachineDefinition<TState, TTrigger>`.
- `Build()` collects every definition problem in one pass (`no-states`, `duplicate-state`, `duplicate-transition-id`, `unknown-source`, `unknown-target`, `ambiguous-transition`, `terminal-source`) and throws `StateMachineDefinitionException` with `Problems`.
- `Fire(current, trigger)` returns a `TransitionResult<TState, TTrigger>` with `PreviousState`, `ResultingState`, `Trigger`, `Outcome`, `TransitionId` and `GuardException`; outcomes are `Accepted`, `Unhandled`, `GuardRejected`, `GuardFailed` and `TerminalState`.
- A throwing guard is caught, logged at Warning through AnointedAutomation.Logging and returned as `GuardFailed` with the exception attached; the state is unchanged.
- The library is pure and synchronous: no I/O, no clock reads, no static mutable state and no third party NuGet dependency.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.
