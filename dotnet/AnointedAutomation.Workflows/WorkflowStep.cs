// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Workflows
{
    /// <summary>
    /// Describes one step in a workflow, with its unique identifier and the steps it depends on.
    /// </summary>
    public sealed class WorkflowStep
    {
        /// <summary>
        /// Creates the step and copies its prerequisites.
        /// </summary>
        /// <param name="id">The unique identifier for this step.</param>
        /// <param name="prerequisites">The identifiers of the steps this step depends on, in declaration order.</param>
        /// <exception cref="ArgumentNullException"><paramref name="prerequisites"/> is null or contains null.</exception>
        /// <exception cref="ArgumentException"><paramref name="id"/> or a prerequisite is null, empty or white space.</exception>
        public WorkflowStep(string id, IEnumerable<string> prerequisites)
        {
            if (prerequisites == null)
            {
                throw new ArgumentNullException(nameof(prerequisites));
            }

            Id = Required(id, nameof(id));
            List<string> copied = new List<string>();
            foreach (string prerequisite in prerequisites)
            {
                copied.Add(Required(prerequisite, nameof(prerequisites)));
            }

            Prerequisites = copied.AsReadOnly();
        }

        /// <summary>
        /// Gets the unique identifier for this step.
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// Gets the identifiers of the steps this step depends on, in declaration order.
        /// </summary>
        public IReadOnlyList<string> Prerequisites { get; }

        /// <summary>
        /// Checks that a text is present and returns it.
        /// </summary>
        /// <param name="text">The text to check.</param>
        /// <param name="parameterName">The parameter name, used in the error message.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="text"/> is empty or white space.</exception>
        private static string Required(string text, string parameterName)
        {
            if (text == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("The step needs a " + parameterName + " text.", parameterName);
            }

            return text;
        }
    }
}
