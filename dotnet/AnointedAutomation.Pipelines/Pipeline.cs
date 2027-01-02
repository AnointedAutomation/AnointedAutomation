// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Logging;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Pipelines
{
    /// <summary>
    /// Starts building a pipeline of ordered processing stages.
    /// </summary>
    public static class Pipeline
    {
        /// <summary>
        /// Creates an empty builder whose input and current value type is <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">The input type of the pipeline and the type carried through its first stage.</typeparam>
        /// <returns>A new builder with no stages.</returns>
        public static PipelineBuilder<T, T> Start<T>()
        {
            return new PipelineBuilder<T, T>(new List<StageEntry>().AsReadOnly());
        }
    }

    /// <summary>
    /// An immutable pipeline of named stages. Runs are independent and safe to start at the same time: every
    /// <see cref="RunAsync"/> call gets its own <see cref="StageContext"/>.
    /// </summary>
    /// <typeparam name="TIn">The input type of the pipeline.</typeparam>
    /// <typeparam name="TOut">The output type of the pipeline.</typeparam>
    public sealed class Pipeline<TIn, TOut>
    {
        private readonly IReadOnlyList<string> stageIds;
        private readonly IReadOnlyList<StageEntry> stages;

        /// <summary>
        /// Creates a pipeline over the given stages, in order.
        /// </summary>
        /// <param name="stages">The stages in run order.</param>
        internal Pipeline(IReadOnlyList<StageEntry> stages)
        {
            this.stages = stages;
            List<string> ids = new List<string>(stages.Count);
            for (int index = 0; index < stages.Count; index++)
            {
                ids.Add(stages[index].Id);
            }

            stageIds = ids.AsReadOnly();
        }

        /// <summary>Gets the stage ids in run order.</summary>
        public IReadOnlyList<string> StageIds
        {
            get
            {
                return stageIds;
            }
        }

        /// <summary>
        /// Runs every stage in order with a new context and returns one result. Stage failure, a stop and
        /// cancellation are reported in the result and never thrown. Cancellation is checked before every stage:
        /// when the token is canceled, the stage that did not start is named in <see cref="PipelineResult{TOut}.StageId"/>
        /// and never runs. A stage that throws becomes <see cref="PipelineOutcome.Failed"/> with the original
        /// exception; a stage that throws <see cref="OperationCanceledException"/> while the token is canceled
        /// becomes <see cref="PipelineOutcome.Canceled"/>.
        /// </summary>
        /// <param name="input">The input value for the first stage.</param>
        /// <param name="cancellationToken">The token that cancels the run before or between stages.</param>
        /// <returns>The run result.</returns>
        public async ValueTask<PipelineResult<TOut>> RunAsync(TIn input, CancellationToken cancellationToken)
        {
            StageContext context = new StageContext(Guid.NewGuid().ToString("N"));
            object? current = input;
            for (int index = 0; index < stages.Count; index++)
            {
                StageEntry entry = stages[index];
                if (cancellationToken.IsCancellationRequested)
                {
                    return new PipelineResult<TOut>(
                        PipelineOutcome.Canceled,
                        default(TOut),
                        entry.Id,
                        "canceled",
                        null,
                        context.RunId);
                }

                StageResultBox box;
                try
                {
                    box = await entry.Run(current, context, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
                {
                    LogMessage.Warning("Pipeline canceled", ex, ("stageId", entry.Id), ("runId", context.RunId));
                    return new PipelineResult<TOut>(
                        PipelineOutcome.Canceled,
                        default(TOut),
                        entry.Id,
                        "canceled",
                        ex,
                        context.RunId);
                }
                catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
                {
                    LogMessage.Error("Pipeline stage failed", ex, ("stageId", entry.Id), ("runId", context.RunId));
                    return new PipelineResult<TOut>(
                        PipelineOutcome.Failed,
                        default(TOut),
                        entry.Id,
                        ex.Message,
                        ex,
                        context.RunId);
                }

                if (box.Kind == StageOutcomeKind.Continue)
                {
                    current = box.Value;
                    continue;
                }

                if (box.Kind == StageOutcomeKind.Stop)
                {
                    return new PipelineResult<TOut>(
                        PipelineOutcome.Stopped,
                        default(TOut),
                        entry.Id,
                        box.Reason,
                        null,
                        context.RunId);
                }

                return new PipelineResult<TOut>(
                    PipelineOutcome.Failed,
                    default(TOut),
                    entry.Id,
                    box.Reason,
                    null,
                    context.RunId);
            }

            TOut value = (TOut)current!;
            return new PipelineResult<TOut>(
                PipelineOutcome.Succeeded,
                value,
                null,
                null,
                null,
                context.RunId);
        }
    }

}
