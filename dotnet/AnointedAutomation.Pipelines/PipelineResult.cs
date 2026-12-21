// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Pipelines
{
    /// <summary>
    /// The outcome of one pipeline run.
    /// </summary>
    public enum PipelineOutcome
    {
        /// <summary>Every stage ran and the pipeline produced a value.</summary>
        Succeeded,

        /// <summary>A stage called <see cref="StageResult{T}.Stop"/> and the later stages did not run.</summary>
        Stopped,

        /// <summary>A stage called <see cref="StageResult{T}.Fail"/> or threw an exception.</summary>
        Failed,

        /// <summary>The caller cancellation token was canceled before a stage started or during a stage.</summary>
        Canceled
    }

    /// <summary>
    /// The result of one pipeline run: the outcome, the value, the responsible stage and the run id.
    /// </summary>
    /// <typeparam name="TOut">The output type of the pipeline.</typeparam>
    public sealed class PipelineResult<TOut>
    {
        /// <summary>
        /// Creates a run result.
        /// </summary>
        /// <param name="outcome">The run outcome.</param>
        /// <param name="value">The output value, set only on <see cref="PipelineOutcome.Succeeded"/>.</param>
        /// <param name="stageId">The responsible stage id, null only on <see cref="PipelineOutcome.Succeeded"/>.</param>
        /// <param name="reason">The stop or fail reason, or <c>canceled</c>, null on success.</param>
        /// <param name="exception">The exception a stage threw, null when the stage did not throw.</param>
        /// <param name="runId">The run id from the run context.</param>
        internal PipelineResult(
            PipelineOutcome outcome,
            TOut? value,
            string? stageId,
            string? reason,
            Exception? exception,
            string runId)
        {
            Outcome = outcome;
            Value = value;
            StageId = stageId;
            Reason = reason;
            Exception = exception;
            RunId = runId;
        }

        /// <summary>Gets the exception a stage threw, unchanged. Null when no stage threw.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public Exception? Exception { get; }

        /// <summary>Gets the run outcome.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public PipelineOutcome Outcome { get; }

        /// <summary>Gets the stop or fail reason, or <c>canceled</c> for a cancellation. Null on success.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Reason { get; }

        /// <summary>Gets the run id of the run that produced this result.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string RunId { get; }

        /// <summary>Gets the id of the stage responsible for a stop, failure or cancellation. Null only on success.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? StageId { get; }

        /// <summary>Gets the output value. Set only when <see cref="Outcome"/> is <see cref="PipelineOutcome.Succeeded"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public TOut? Value { get; }
    }
}
