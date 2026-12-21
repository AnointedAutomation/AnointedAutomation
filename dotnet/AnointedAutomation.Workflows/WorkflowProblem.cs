// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Workflows
{
    /// <summary>
    /// Describes one problem in a workflow definition, with the step identifiers involved.
    /// </summary>
    public sealed class WorkflowProblem
    {
        /// <summary>
        /// Creates a definition problem.
        /// </summary>
        /// <param name="code">The problem code: <c>duplicate-id</c>, <c>unknown-prerequisite</c> or <c>cycle</c>.</param>
        /// <param name="stepIds">The identifiers of the steps involved, in declaration or edge order.</param>
        /// <exception cref="ArgumentNullException"><paramref name="code"/> or <paramref name="stepIds"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="code"/> or a step identifier is empty or white space.</exception>
        public WorkflowProblem(string code, IEnumerable<string> stepIds)
        {
            if (code == null)
            {
                throw new ArgumentNullException(nameof(code));
            }

            if (stepIds == null)
            {
                throw new ArgumentNullException(nameof(stepIds));
            }

            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("The problem needs a code text.", nameof(code));
            }

            Code = code;
            List<string> copied = new List<string>();
            foreach (string stepId in stepIds)
            {
                if (stepId == null)
                {
                    throw new ArgumentNullException(nameof(stepIds));
                }

                if (string.IsNullOrWhiteSpace(stepId))
                {
                    throw new ArgumentException("The problem step identifiers need text.", nameof(stepIds));
                }

                copied.Add(stepId);
            }

            StepIds = copied.AsReadOnly();
        }

        /// <summary>
        /// Gets the problem code: <c>duplicate-id</c>, <c>unknown-prerequisite</c> or <c>cycle</c>.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// Gets the identifiers of the steps involved.
        /// </summary>
        public IReadOnlyList<string> StepIds { get; }
    }
}
