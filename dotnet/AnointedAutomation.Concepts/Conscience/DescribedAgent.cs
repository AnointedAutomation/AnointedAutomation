// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// An <see cref="IAgent"/> built from an identity and a description, so a caller can name any
    /// neighbor, including a machine or another AI agent, without a kind.
    /// </summary>
    public sealed record DescribedAgent : IAgent
    {
        /// <summary>
        /// Creates a described agent.
        /// </summary>
        /// <param name="id">The stable identity. Not null or blank.</param>
        /// <param name="description">What the agent is. Not null or blank.</param>
        /// <exception cref="ArgumentException">The id or the description is null or blank.</exception>
        public DescribedAgent(string id, string description)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An agent needs an id.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(description))
            {
                throw new ArgumentException("An agent needs a description.", nameof(description));
            }

            Id = id;
            Description = description;
        }

        /// <summary>What the agent is, in plain words.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Description { get; }

        /// <summary>The stable identity of the agent.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }

        /// <inheritdoc/>
        public override string ToString()
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder(nameof(DescribedAgent));
            builder.Append(" { ");
            builder.Append("Id = ").Append(Id);
            builder.Append(", Description = ").Append(Description);
            return builder.Append(" }").ToString();
        }
    }
}
