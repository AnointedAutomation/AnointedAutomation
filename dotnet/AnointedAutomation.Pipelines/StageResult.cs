// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Pipelines
{
    /// <summary>
    /// The result of one stage: continue with a value for the next stage, stop the pipeline, or fail the pipeline.
    /// </summary>
    /// <typeparam name="T">The type passed to the next stage when the stage continues.</typeparam>
    public readonly struct StageResult<T>
    {
        private readonly StageOutcomeKind kind;
        private readonly T? value;
        private readonly string? reason;

        private StageResult(StageOutcomeKind kind, T? value, string? reason)
        {
            this.kind = kind;
            this.value = value;
            this.reason = reason;
        }

        /// <summary>Gets the stage outcome kind.</summary>
        internal StageOutcomeKind Kind
        {
            get
            {
                return kind;
            }
        }

        /// <summary>
        /// Continues the pipeline with the value for the next stage.
        /// </summary>
        /// <param name="value">The value for the next stage.</param>
        /// <returns>The stage result.</returns>
        public static StageResult<T> Continue(T value)
        {
            return new StageResult<T>(StageOutcomeKind.Continue, value, null);
        }

        /// <summary>
        /// Fails the pipeline with a reason and no exception. The run returns <see cref="PipelineOutcome.Failed"/>.
        /// </summary>
        /// <param name="reason">Why the pipeline failed; must not be null or white space.</param>
        /// <returns>The stage result.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="reason"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="reason"/> is empty or white space.</exception>
        public static StageResult<T> Fail(string reason)
        {
            RequireReason(reason, nameof(reason));
            return new StageResult<T>(StageOutcomeKind.Fail, default(T), reason);
        }

        /// <summary>
        /// Stops the pipeline before the next stage runs. The run returns <see cref="PipelineOutcome.Stopped"/>.
        /// </summary>
        /// <param name="reason">Why the pipeline stopped; must not be null or white space.</param>
        /// <returns>The stage result.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="reason"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="reason"/> is empty or white space.</exception>
        public static StageResult<T> Stop(string reason)
        {
            RequireReason(reason, nameof(reason));
            return new StageResult<T>(StageOutcomeKind.Stop, default(T), reason);
        }

        /// <summary>
        /// Converts the typed result to the type-erased box a pipeline carries between stages.
        /// </summary>
        /// <returns>The box.</returns>
        internal StageResultBox ToBox()
        {
            if (kind == StageOutcomeKind.Continue)
            {
                return StageResultBox.Continue(value);
            }

            if (kind == StageOutcomeKind.Stop)
            {
                return StageResultBox.Stop(reason);
            }

            return StageResultBox.Fail(reason);
        }

        /// <summary>
        /// Checks that a stop or fail reason is not null or white space.
        /// </summary>
        /// <param name="reason">The reason to check.</param>
        /// <param name="parameterName">The parameter name, used in the error message.</param>
        private static void RequireReason(string reason, string parameterName)
        {
            if (reason == null)
            {
                throw new ArgumentNullException(parameterName, "The " + parameterName + " must not be null; the value is null.");
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("The " + parameterName + " must not be blank, but it is '" + reason + "'.", parameterName);
            }
        }
    }
}
