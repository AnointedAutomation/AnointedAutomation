// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Workflows
{
    /// <summary>
    /// Thrown when a caller applies an event that a step does not accept in its current status, or starts a step before its prerequisites succeed.
    /// </summary>
    public sealed class WorkflowTransitionException : Exception
    {
        /// <summary>
        /// Creates the exception with the step identifier, current status and event.
        /// </summary>
        /// <param name="stepId">The identifier of the step.</param>
        /// <param name="currentStatus">The step status before the event.</param>
        /// <param name="stepEvent">The event the caller supplied.</param>
        /// <exception cref="ArgumentNullException"><paramref name="stepId"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="stepId"/> is empty or white space.</exception>
        public WorkflowTransitionException(string stepId, StepStatus currentStatus, StepEvent stepEvent)
            : base(BuildMessage(stepId, currentStatus, stepEvent))
        {
            StepId = stepId;
            CurrentStatus = currentStatus;
            StepEvent = stepEvent;
        }

        /// <summary>
        /// Gets the step status before the refused event.
        /// </summary>
        public StepStatus CurrentStatus { get; }

        /// <summary>
        /// Gets the event the caller supplied.
        /// </summary>
        public StepEvent StepEvent { get; }

        /// <summary>
        /// Gets the identifier of the step whose transition was refused.
        /// </summary>
        public string StepId { get; }

        /// <summary>
        /// Builds the message that names the step identifier, status and event.
        /// </summary>
        /// <param name="stepId">The identifier of the step.</param>
        /// <param name="currentStatus">The step status before the event.</param>
        /// <param name="stepEvent">The event the caller supplied.</param>
        /// <returns>The exception message.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="stepId"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="stepId"/> is empty or white space.</exception>
        private static string BuildMessage(string stepId, StepStatus currentStatus, StepEvent stepEvent)
        {
            if (stepId == null)
            {
                throw new ArgumentNullException(nameof(stepId));
            }

            if (string.IsNullOrWhiteSpace(stepId))
            {
                throw new ArgumentException("The step identifier needs text.", nameof(stepId));
            }

            return "Step '" + stepId + "' in status " + currentStatus + " does not accept event " + stepEvent + ".";
        }
    }
}
