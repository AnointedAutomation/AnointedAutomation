// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Pipelines
{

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
