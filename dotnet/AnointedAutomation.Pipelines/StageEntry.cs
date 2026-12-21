// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Pipelines
{
    /// <summary>
    /// The kind of value a stage produces before it is mapped to a <see cref="PipelineOutcome"/>.
    /// </summary>
    internal enum StageOutcomeKind
    {
        /// <summary>The stage passed a value to the next stage.</summary>
        Continue,

        /// <summary>The stage stopped the pipeline with a reason.</summary>
        Stop,

        /// <summary>The stage failed the pipeline with a reason and no exception.</summary>
        Fail
    }

    /// <summary>
    /// One stage result with its value erased to <see cref="object"/>, so every stage in a pipeline shares one
    /// delegate shape.
    /// </summary>
    internal readonly struct StageResultBox
    {
        private readonly StageOutcomeKind kind;
        private readonly object? value;
        private readonly string? reason;

        private StageResultBox(StageOutcomeKind kind, object? value, string? reason)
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

        /// <summary>Gets the value passed to the next stage, null for <see cref="StageOutcomeKind.Stop"/> and <see cref="StageOutcomeKind.Fail"/>.</summary>
        internal object? Value
        {
            get
            {
                return value;
            }
        }

        /// <summary>Gets the stop or fail reason, null for <see cref="StageOutcomeKind.Continue"/>.</summary>
        internal string? Reason
        {
            get
            {
                return reason;
            }
        }

        /// <summary>Creates a continue box holding the value for the next stage.</summary>
        /// <param name="value">The value for the next stage.</param>
        /// <returns>The box.</returns>
        internal static StageResultBox Continue(object? value)
        {
            return new StageResultBox(StageOutcomeKind.Continue, value, null);
        }

        /// <summary>Creates a stop box with the reason.</summary>
        /// <param name="reason">The non-blank stop reason.</param>
        /// <returns>The box.</returns>
        internal static StageResultBox Stop(string? reason)
        {
            return new StageResultBox(StageOutcomeKind.Stop, null, reason);
        }

        /// <summary>Creates a fail box with the reason.</summary>
        /// <param name="reason">The non-blank fail reason.</param>
        /// <returns>The box.</returns>
        internal static StageResultBox Fail(string? reason)
        {
            return new StageResultBox(StageOutcomeKind.Fail, null, reason);
        }
    }

    /// <summary>
    /// One named stage in a built pipeline as a type-erased delegate.
    /// </summary>
    internal sealed class StageEntry
    {
        private readonly Func<object?, StageContext, CancellationToken, ValueTask<StageResultBox>> run;

        /// <summary>
        /// Creates a stage entry.
        /// </summary>
        /// <param name="id">The non-blank stage id, unique in its pipeline.</param>
        /// <param name="run">The delegate that runs the stage.</param>
        internal StageEntry(string id, Func<object?, StageContext, CancellationToken, ValueTask<StageResultBox>> run)
        {
            Id = id;
            this.run = run;
        }

        /// <summary>Gets the stage id.</summary>
        internal string Id { get; }

        /// <summary>
        /// Runs the stage with the value from the previous stage.
        /// </summary>
        /// <param name="input">The value passed in.</param>
        /// <param name="context">The per-run context.</param>
        /// <param name="cancellationToken">The caller cancellation token.</param>
        /// <returns>The stage result box.</returns>
        internal ValueTask<StageResultBox> Run(object? input, StageContext context, CancellationToken cancellationToken)
        {
            return run(input, context, cancellationToken);
        }
    }
}
