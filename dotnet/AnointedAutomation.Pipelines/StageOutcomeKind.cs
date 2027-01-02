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
}
