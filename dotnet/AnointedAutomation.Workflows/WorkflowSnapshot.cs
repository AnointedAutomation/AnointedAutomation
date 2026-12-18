// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.Workflows
{
    /// <summary>
    /// An immutable record of each workflow step's status at one point in time.
    /// </summary>
    public sealed class WorkflowSnapshot
    {
        private readonly IReadOnlyDictionary<string, StepStatus> statuses;

        /// <summary>
        /// Creates a snapshot from a status map. The map is copied, so later changes do not affect this snapshot.
        /// </summary>
        /// <param name="statuses">The status for each workflow step identifier.</param>
        /// <exception cref="ArgumentNullException"><paramref name="statuses"/> is null.</exception>
        internal WorkflowSnapshot(Dictionary<string, StepStatus> statuses)
        {
            if (statuses == null)
            {
                throw new ArgumentNullException(nameof(statuses));
            }

            this.statuses = new ReadOnlyDictionary<string, StepStatus>(
                new Dictionary<string, StepStatus>(statuses, StringComparer.Ordinal));
        }

        /// <summary>
        /// Gets the status of every step, keyed by step identifier with ordinal string comparison.
        /// </summary>
        public IReadOnlyDictionary<string, StepStatus> Statuses
        {
            get { return statuses; }
        }

        /// <summary>
        /// Gets the status of one step.
        /// </summary>
        /// <param name="stepId">The identifier of the step.</param>
        /// <returns>The step status in this snapshot.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="stepId"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="stepId"/> is empty, white space or not in this snapshot.</exception>
        public StepStatus StatusOf(string stepId)
        {
            if (stepId == null)
            {
                throw new ArgumentNullException(nameof(stepId));
            }

            if (string.IsNullOrWhiteSpace(stepId))
            {
                throw new ArgumentException("The step identifier needs text.", nameof(stepId));
            }

            StepStatus status;
            if (!statuses.TryGetValue(stepId, out status))
            {
                throw new ArgumentException("The snapshot has no step with identifier '" + stepId + "'.", nameof(stepId));
            }

            return status;
        }
    }
}
