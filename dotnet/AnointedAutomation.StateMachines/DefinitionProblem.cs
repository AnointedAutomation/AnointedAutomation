// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.StateMachines
{
    /// <summary>
    /// One problem found in a state machine definition when <see cref="StateMachineBuilder{TState, TTrigger}.Build"/> runs.
    /// </summary>
    public sealed class DefinitionProblem
    {
        /// <summary>
        /// Creates one definition problem.
        /// </summary>
        /// <param name="code">The problem code, such as <c>unknown-target</c>.</param>
        /// <param name="transitionId">The transition id the problem belongs to, or an empty string when the problem is not tied to a transition.</param>
        /// <param name="message">A plain-language description of the problem.</param>
        /// <exception cref="ArgumentNullException"><paramref name="code"/>, <paramref name="transitionId"/> or <paramref name="message"/> is null.</exception>
        public DefinitionProblem(string code, string transitionId, string message)
        {
            ArgumentNullException.ThrowIfNull(code);
            ArgumentNullException.ThrowIfNull(transitionId);
            ArgumentNullException.ThrowIfNull(message);

            Code = code;
            TransitionId = transitionId;
            Message = message;
        }

        /// <summary>
        /// The problem code: <c>duplicate-state</c>, <c>duplicate-transition-id</c>, <c>unknown-source</c>,
        /// <c>unknown-target</c>, <c>ambiguous-transition</c>, <c>terminal-source</c> or <c>no-states</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Code { get; }

        /// <summary>
        /// A plain-language description of the problem.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Message { get; }

        /// <summary>
        /// The transition id the problem belongs to, or an empty string when the problem is not tied to a transition.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string TransitionId { get; }
    }
}
