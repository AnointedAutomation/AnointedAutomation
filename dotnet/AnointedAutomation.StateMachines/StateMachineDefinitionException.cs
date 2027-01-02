// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.StateMachines
{

    /// <summary>
    /// Thrown by <see cref="StateMachineBuilder{TState, TTrigger}.Build"/> when the definition has one or more problems.
    /// <see cref="Problems"/> lists every problem found in one pass.
    /// </summary>
    public sealed class StateMachineDefinitionException : Exception
    {
        /// <summary>
        /// Creates an exception carrying every problem found in the definition.
        /// </summary>
        /// <param name="message">The message that lists each problem code and transition id.</param>
        /// <param name="problems">Every problem found in the definition.</param>
        /// <exception cref="ArgumentNullException"><paramref name="message"/> or <paramref name="problems"/> is null.</exception>
        public StateMachineDefinitionException(string message, IReadOnlyList<DefinitionProblem> problems)
            : base(message)
        {
            ArgumentNullException.ThrowIfNull(message);
            ArgumentNullException.ThrowIfNull(problems);

            List<DefinitionProblem> copy = new List<DefinitionProblem>(problems);
            Problems = copy.AsReadOnly();
        }

        /// <summary>
        /// Every problem found in the definition, in the order they were found.
        /// </summary>
        public IReadOnlyList<DefinitionProblem> Problems { get; }
    }
}
