// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// One agent an action touches, and how. Every conscience check names its neighbors this way,
    /// including the indirect ones and the ones that are not human, because a neighbor is any agent
    /// the action can affect (Luke 10:25-37).
    /// </summary>
    public sealed record Neighbor
    {
        /// <summary>
        /// Creates a neighbor.
        /// </summary>
        /// <param name="agent">The agent the action affects. Not null.</param>
        /// <param name="effect">How the action touches this agent. Not null or blank.</param>
        /// <param name="isDirect">True when the action touches the agent directly, false when the effect is indirect.</param>
        /// <exception cref="ArgumentNullException">The agent is null.</exception>
        /// <exception cref="ArgumentException">The effect is null or blank.</exception>
        public Neighbor(IAgent agent, string effect, bool isDirect)
        {
            if (agent == null)
            {
                throw new ArgumentNullException(nameof(agent));
            }

            if (string.IsNullOrWhiteSpace(effect))
            {
                throw new ArgumentException("A neighbor needs the effect the action has on it.", nameof(effect));
            }

            Agent = agent;
            Effect = effect;
            this.isDirect = isDirect;
        }

        /// <summary>The agent the action affects.</summary>
        public IAgent Agent { get; }

        /// <summary>How the action touches this agent.</summary>
        public string Effect { get; }

        /// <summary>True when the action touches the agent directly, false when the effect is indirect.</summary>
        public bool isDirect { get; }
    }
}
