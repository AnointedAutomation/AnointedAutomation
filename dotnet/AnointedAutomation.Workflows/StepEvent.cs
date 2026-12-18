// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Workflows
{
    /// <summary>
    /// Describes an event that advances a workflow step through its lifecycle.
    /// </summary>
    public enum StepEvent
    {
        /// <summary>
        /// Start the step.
        /// </summary>
        Start = 0,

        /// <summary>
        /// The step succeeded.
        /// </summary>
        Succeed = 1,

        /// <summary>
        /// The step failed.
        /// </summary>
        Fail = 2,

        /// <summary>
        /// The step is blocked because a prerequisite failed. Internal use only; callers cannot apply it.
        /// </summary>
        Block = 3
    }
}
