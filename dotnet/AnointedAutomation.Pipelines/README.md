# AnointedAutomation.Pipelines

Jesus is King ✝️

Compose ordered processing stages with cancellation: typed sync and async stages, per-run context and one result
(succeeded, stopped, failed, canceled) naming the responsible stage.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Pipelines.svg)](https://www.nuget.org/packages/AnointedAutomation.Pipelines) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Pipelines.svg)](https://www.nuget.org/packages/AnointedAutomation.Pipelines)

## Installation

```bash
dotnet add package AnointedAutomation.Pipelines
```

- Target framework: `net10.0`
- Dependencies: AnointedAutomation.Logging

## Quick start

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Pipelines;

Pipeline<int, string> pipeline = Pipeline.Start<int>()
    .Then("double", (value, context) => StageResult<int>.Continue(value * 2))
    .ThenAsync("format", async (value, context, cancellationToken) =>
    {
        await Task.Yield();
        context.Items["formatted"] = value.ToString();
        return StageResult<string>.Continue(value.ToString());
    })
    .Build();

PipelineResult<string> result = await pipeline.RunAsync(21, CancellationToken.None);
Console.WriteLine(result.Outcome); // Succeeded
Console.WriteLine(result.Value);   // 42
```

## Public contract

Namespace: `AnointedAutomation.Pipelines`.

| Type | Kind | Purpose |
|---|---|---|
| `Pipeline` | static class | `Start<T>()` returns an empty `PipelineBuilder<T, T>`. |
| `PipelineBuilder<TIn, TCurrent>` | sealed class | `Then(stageId, stage)` adds a sync stage, `ThenAsync(stageId, stage)` adds an async stage, `Build()` returns `Pipeline<TIn, TCurrent>`. Every call returns a new builder with a copied stage list. |
| `Pipeline<TIn, TOut>` | sealed class | The immutable pipeline: `StageIds` (run order) and `RunAsync(input, cancellationToken)`. |
| `StageResult<T>` | readonly struct | `Continue(value)` passes the value to the next stage, `Stop(reason)` stops the pipeline, `Fail(reason)` fails it. |
| `StageContext` | sealed class | One run's context: `RunId` (`Guid.NewGuid().ToString("N")`) and `Items` (empty ordinal dictionary). |
| `PipelineResult<TOut>` | sealed class | One run's result: `Outcome`, `Value` (only on `Succeeded`), `StageId` (null only on `Succeeded`), `Reason` (stop or fail reason, or `canceled`), `Exception`, `RunId`. |
| `PipelineOutcome` | enum | `Succeeded`, `Stopped`, `Failed`, `Canceled`. |

What `RunAsync` does:

- Every call creates a new `StageContext`, so concurrent runs share nothing. A built pipeline is immutable and
  thread safe.
- Before each stage the caller token is checked with `cancellationToken.IsCancellationRequested`. When it is set,
  the run returns `Canceled` with `StageId` set to the stage that did not start, and that stage never runs.
- A stage returns `Continue` to pass its value to the next stage, `Stop` to return `Stopped` with the reason, or
  `Fail` to return `Failed` with the reason and no exception. Later stages never run after a stop or failure.
- An empty pipeline returns `Succeeded` with the input value unchanged.
- A stage that throws an exception is logged at Error through `AnointedAutomation.Logging` with `stageId` and
  `runId`, and the run returns `Failed` with the original exception instance in `Exception` (not wrapped) and the
  stage id. `Reason` is the exception message.
- A stage that throws `OperationCanceledException` while the caller token is canceled is logged at Warning with
  `stageId` and `runId`, and the run returns `Canceled` with `stageId` and the exception. Cancellation is reported,
  not thrown.
- `RunAsync` never throws for stage failure or cancellation. Callers branch on one `PipelineResult<TOut>`.

## Failure behavior

Invalid input throws at once and names the parameter and the bad value:

| Exception | When |
|---|---|
| `ArgumentNullException` | `Then` or `ThenAsync` gets a null stage id or a null stage delegate; `StageResult<T>.Stop` or `Fail` gets a null reason. |
| `ArgumentException` | `Then` or `ThenAsync` gets a blank stage id or a stage id already used in the pipeline (ordinal comparison); `StageResult<T>.Stop` or `Fail` gets a blank reason. |

## API overview

| Member | Signature |
|---|---|
| `Pipeline.Start<T>()` | Returns `PipelineBuilder<T, T>` with no stages. |
| `PipelineBuilder<TIn, TCurrent>.Then<TNext>(stageId, stage)` | `Func<TCurrent, StageContext, StageResult<TNext>>` returns a new builder. |
| `PipelineBuilder<TIn, TCurrent>.ThenAsync<TNext>(stageId, stage)` | `Func<TCurrent, StageContext, CancellationToken, ValueTask<StageResult<TNext>>>` returns a new builder. |
| `PipelineBuilder<TIn, TCurrent>.Build()` | Returns `Pipeline<TIn, TCurrent>`. |
| `Pipeline<TIn, TOut>.StageIds` | The stage ids in run order. |
| `Pipeline<TIn, TOut>.RunAsync(input, cancellationToken)` | Runs the stages and returns `ValueTask<PipelineResult<TOut>>`. |
| `StageResult<T>.Continue(value)`, `Stop(reason)`, `Fail(reason)` | Stage results. |
| `StageContext.RunId`, `StageContext.Items` | The per-run id and shared item dictionary. |
| `PipelineResult<TOut>.Outcome`, `Value`, `StageId`, `Reason`, `Exception`, `RunId` | The run result. |

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
