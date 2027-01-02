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
}
