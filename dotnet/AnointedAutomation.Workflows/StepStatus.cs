// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Workflows
{
    /// <summary>
    /// Describes the current status of a workflow step.
    /// </summary>
    public enum StepStatus
    {
        /// <summary>
        /// The step has not started yet.
        /// </summary>
        Pending = 0,

        /// <summary>
        /// The step is currently running.
        /// </summary>
        Running = 1,

        /// <summary>
        /// The step completed successfully.
        /// </summary>
        Succeeded = 2,

        /// <summary>
        /// The step failed.
        /// </summary>
        Failed = 3,

        /// <summary>
        /// The step is blocked because a prerequisite failed.
        /// </summary>
        Blocked = 4
    }
}
