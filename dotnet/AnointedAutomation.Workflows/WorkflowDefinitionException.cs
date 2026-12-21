// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Workflows
{
    /// <summary>
    /// Thrown when a workflow definition has one or more problems. The message lists every problem and its step identifiers.
    /// </summary>
    public sealed class WorkflowDefinitionException : Exception
    {
        /// <summary>
        /// Creates the exception from every definition problem found.
        /// </summary>
        /// <param name="problems">The problems found in the definition; must contain at least one item.</param>
        /// <exception cref="ArgumentNullException"><paramref name="problems"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="problems"/> is empty or contains null.</exception>
        public WorkflowDefinitionException(IEnumerable<WorkflowProblem> problems)
            : base(BuildMessage(problems))
        {
            List<WorkflowProblem> copied = new List<WorkflowProblem>();
            foreach (WorkflowProblem problem in problems)
            {
                copied.Add(problem);
            }

            Problems = copied.AsReadOnly();
        }

        /// <summary>
        /// Gets every problem found in the definition.
        /// </summary>
        public IReadOnlyList<WorkflowProblem> Problems { get; }

        /// <summary>
        /// Builds the message that lists every problem and the identifiers of the steps involved.
        /// </summary>
        /// <param name="problems">The problems to list.</param>
        /// <returns>The exception message.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="problems"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="problems"/> is empty or contains null.</exception>
        private static string BuildMessage(IEnumerable<WorkflowProblem> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            List<WorkflowProblem> collected = new List<WorkflowProblem>();
            foreach (WorkflowProblem problem in problems)
            {
                if (problem == null)
                {
                    throw new ArgumentException("The problem list cannot contain null.", nameof(problems));
                }

                collected.Add(problem);
            }

            if (collected.Count == 0)
            {
                throw new ArgumentException("The problem list needs at least one problem.", nameof(problems));
            }

            StringBuilder message = new StringBuilder();
            message.Append("The workflow definition has ");
            message.Append(collected.Count);
            message.Append(collected.Count == 1 ? " problem:" : " problems:");
            for (int i = 0; i < collected.Count; i++)
            {
                WorkflowProblem problem = collected[i];
                message.Append(" ");
                message.Append(problem.Code);
                message.Append(" [");
                for (int j = 0; j < problem.StepIds.Count; j++)
                {
                    if (j > 0)
                    {
                        message.Append(", ");
                    }

                    message.Append(problem.StepIds[j]);
                }

                message.Append("]");
                if (i < collected.Count - 1)
                {
                    message.Append(";");
                }
            }

            return message.ToString();
        }
    }
}
