// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Pipelines
{
    /// <summary>
    /// Builds an ordered pipeline of named stages. Every call returns a new builder with a copied stage list;
    /// the builder is immutable and thread safe.
    /// </summary>
    /// <typeparam name="TIn">The input type of the pipeline.</typeparam>
    /// <typeparam name="TCurrent">The type carried into the next stage.</typeparam>
    public sealed class PipelineBuilder<TIn, TCurrent>
    {
        private readonly IReadOnlyList<StageEntry> stages;

        /// <summary>
        /// Creates a builder over a copy of the given stage list.
        /// </summary>
        /// <param name="stages">The stages added so far, in order.</param>
        internal PipelineBuilder(IReadOnlyList<StageEntry> stages)
        {
            this.stages = stages;
        }

        /// <summary>
        /// Builds an immutable pipeline from the stages added so far.
        /// </summary>
        /// <returns>The built pipeline, which can run any number of times and from several threads at once.</returns>
        public Pipeline<TIn, TCurrent> Build()
        {
            return new Pipeline<TIn, TCurrent>(stages);
        }

        /// <summary>
        /// Adds a synchronous stage that takes the current value and returns a result with the next value type.
        /// </summary>
        /// <typeparam name="TNext">The type passed to the next stage.</typeparam>
        /// <param name="stageId">The stage id; must not be null, blank, or already used in this pipeline.</param>
        /// <param name="stage">The stage delegate.</param>
        /// <returns>A new builder with the stage added.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="stageId"/> or <paramref name="stage"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="stageId"/> is blank or already used in this pipeline.</exception>
        public PipelineBuilder<TIn, TNext> Then<TNext>(
            string stageId,
            Func<TCurrent, StageContext, StageResult<TNext>> stage)
        {
            string id = RequireStageId(stageId, nameof(stageId), stages);
            if (stage == null)
            {
                throw new ArgumentNullException(
                    nameof(stage),
                    "The " + nameof(stage) + " delegate must not be null; the value is null.");
            }

            Func<object?, StageContext, CancellationToken, ValueTask<StageResultBox>> run =
                (input, context, cancellationToken) =>
                {
                    TCurrent current = (TCurrent)input!;
                    StageResult<TNext> result = stage(current, context);
                    return new ValueTask<StageResultBox>(result.ToBox());
                };

            return new PipelineBuilder<TIn, TNext>(Append(stages, new StageEntry(id, run)));
        }

        /// <summary>
        /// Adds an asynchronous stage that takes the current value, the run context and the caller cancellation
        /// token, and returns a result with the next value type.
        /// </summary>
        /// <typeparam name="TNext">The type passed to the next stage.</typeparam>
        /// <param name="stageId">The stage id; must not be null, blank, or already used in this pipeline.</param>
        /// <param name="stage">The asynchronous stage delegate.</param>
        /// <returns>A new builder with the stage added.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="stageId"/> or <paramref name="stage"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="stageId"/> is blank or already used in this pipeline.</exception>
        public PipelineBuilder<TIn, TNext> ThenAsync<TNext>(
            string stageId,
            Func<TCurrent, StageContext, CancellationToken, ValueTask<StageResult<TNext>>> stage)
        {
            string id = RequireStageId(stageId, nameof(stageId), stages);
            if (stage == null)
            {
                throw new ArgumentNullException(
                    nameof(stage),
                    "The " + nameof(stage) + " delegate must not be null; the value is null.");
            }

            Func<object?, StageContext, CancellationToken, ValueTask<StageResultBox>> run =
                async (input, context, cancellationToken) =>
                {
                    TCurrent current = (TCurrent)input!;
                    StageResult<TNext> result = await stage(current, context, cancellationToken).ConfigureAwait(false);
                    return result.ToBox();
                };

            return new PipelineBuilder<TIn, TNext>(Append(stages, new StageEntry(id, run)));
        }

        /// <summary>
        /// Copies the stage list and appends one stage.
        /// </summary>
        /// <param name="existing">The stages added so far.</param>
        /// <param name="entry">The stage to add.</param>
        /// <returns>The new read-only stage list.</returns>
        private static IReadOnlyList<StageEntry> Append(IReadOnlyList<StageEntry> existing, StageEntry entry)
        {
            List<StageEntry> copy = new List<StageEntry>(existing.Count + 1);
            for (int index = 0; index < existing.Count; index++)
            {
                copy.Add(existing[index]);
            }

            copy.Add(entry);
            return copy.AsReadOnly();
        }

        /// <summary>
        /// Checks that a stage id is not null or blank and is not already used in the pipeline.
        /// </summary>
        /// <param name="stageId">The stage id to check.</param>
        /// <param name="parameterName">The parameter name, used in the error message.</param>
        /// <param name="existing">The stages added so far.</param>
        /// <returns>The checked stage id.</returns>
        private static string RequireStageId(string stageId, string parameterName, IReadOnlyList<StageEntry> existing)
        {
            if (stageId == null)
            {
                throw new ArgumentNullException(
                    parameterName,
                    "The " + parameterName + " must not be null; the value is null.");
            }

            if (string.IsNullOrWhiteSpace(stageId))
            {
                throw new ArgumentException(
                    "The " + parameterName + " must not be blank, but it is '" + stageId + "'.",
                    parameterName);
            }

            for (int index = 0; index < existing.Count; index++)
            {
                if (string.Equals(existing[index].Id, stageId, StringComparison.Ordinal))
                {
                    throw new ArgumentException(
                        "The stage id '" + stageId + "' is already used in this pipeline.",
                        parameterName);
                }
            }

            return stageId;
        }
    }
}
