// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// Any agent an action can affect: a person, a machine, an AI agent, or any other mind. The interface
    /// is deliberately open, with an identity and a description and no kind, so a neighbor is never
    /// limited to a list of known kinds (Luke 10:25-37: the neighbor is whoever is in front of you).
    /// </summary>
    public interface IAgent
    {
        /// <summary>What the agent is, in plain words, for example <c>another AI agent</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        string Description { get; }

        /// <summary>The stable identity of the agent, for example <c>agent:reviewer-bot</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        string Id { get; }
    }
}
