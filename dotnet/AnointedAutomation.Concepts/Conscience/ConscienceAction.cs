// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using AnointedAutomation.Concepts.Reasoning;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// One described agent action for a conscience check: who acts, what it does in plain words, the intent
    /// behind it, the traits it declares from the closed <see cref="ActionTrait"/> list, and every
    /// <see cref="Neighbor"/> it can affect. The traits are what the rules read; the free text is for the
    /// reader, so no layer parses it.
    /// </summary>
    public sealed record ConscienceAction
    {
        /// <summary>
        /// Creates a described action.
        /// </summary>
        /// <param name="id">The stable identity of the action. Not null or blank.</param>
        /// <param name="actor">The agent that acts. Not null.</param>
        /// <param name="description">What the action does, in plain words. Not null or blank.</param>
        /// <param name="intent">Why the actor does it, in plain words. Not null or blank.</param>
        /// <param name="traits">The traits the action declares. Not null; every value is defined.</param>
        /// <param name="affects">The neighbors the action can affect. Not null; empty only for own work.</param>
        /// <exception cref="ArgumentNullException">The actor, the trait list or the neighbor list is null.</exception>
        /// <exception cref="ArgumentException">An identity, description or intent is blank, a trait is undefined, or the action can touch another agent and names no neighbor.</exception>
        public ConscienceAction(
            string id,
            IAgent actor,
            string description,
            string intent,
            IReadOnlyList<ActionTrait> traits,
            IReadOnlyList<Neighbor> affects)
        {
            ReasoningGuard.NotBlank(id, nameof(id));
            ReasoningGuard.NotNull(actor, nameof(actor));
            ReasoningGuard.NotBlank(description, nameof(description));
            ReasoningGuard.NotBlank(intent, nameof(intent));
            IReadOnlyList<ActionTrait> traitList = ReasoningGuard.CopyOf(traits, nameof(traits));
            IReadOnlyList<Neighbor> neighbors = ReasoningGuard.CopyOf(affects, nameof(affects));

            for (int i = 0; i < traitList.Count; i++)
            {
                if (!Enum.IsDefined(typeof(ActionTrait), traitList[i]))
                {
                    throw new ArgumentException(
                        "No action trait has value " + (int)traitList[i] + ".",
                        nameof(traits));
                }
            }

            // The owner rule: a neighbor is any agent, so an action that can reach one must name it.
            if (neighbors.Count == 0 && !TouchesOnlyOwnWork(traitList))
            {
                throw new ArgumentException(
                    "every action that can touch another agent names its neighbors",
                    nameof(affects));
            }

            Id = id;
            Actor = actor;
            Description = description;
            Intent = intent;
            Traits = traitList;
            Affects = neighbors;
        }

        /// <summary>The agent that acts.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IAgent Actor { get; }

        /// <summary>The neighbors the action can affect.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<Neighbor> Affects { get; }

        /// <summary>What the action does, in plain words.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Description { get; }

        /// <summary>The stable identity of the action.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }

        /// <summary>Why the actor does it, in plain words.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Intent { get; }

        /// <summary>The traits the action declares, as the caller gave them.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<ActionTrait> Traits { get; }

        /// <inheritdoc/>
        public override string ToString()
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder(nameof(ConscienceAction));
            builder.Append(" { ");
            builder.Append("Id = ").Append(Id);
            builder.Append(", Actor = ").Append(Actor);
            builder.Append(", Description = ").Append(Description);
            builder.Append(", Intent = ").Append(Intent);
            builder.Append(", Traits = ").Append(Traits);
            builder.Append(", Affects = ").Append(Affects);
            return builder.Append(" }").ToString();
        }

        /// <summary>True when every trait is own work: reading or writing only the actor's own data, or a local computation.</summary>
        /// <param name="traits">The declared traits.</param>
        /// <returns>True when no trait can reach another agent.</returns>
        private static bool TouchesOnlyOwnWork(IReadOnlyList<ActionTrait> traits)
        {
            for (int i = 0; i < traits.Count; i++)
            {
                ActionTrait trait = traits[i];
                if (trait != ActionTrait.ReadsOwnData && trait != ActionTrait.RunsLocalComputation)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
