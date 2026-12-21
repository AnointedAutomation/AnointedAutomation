// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using AnointedAutomation.Concepts.Reasoning;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// What a conscience layer decided about one action: the verdict, the layer that decided it, the charter
    /// facets upheld and violated, the sins hit, the Scripture behind both, the neighbors the action affects,
    /// a plain reason, and a loving alternative when one exists. A settled verdict is never
    /// <see cref="ConscienceVerdict.Unknown"/>.
    /// </summary>
    public sealed record ConscienceResult
    {
        /// <summary>
        /// Creates a result.
        /// </summary>
        /// <param name="actionId">The identity of the action judged. Not null or blank.</param>
        /// <param name="verdict">The verdict; <see cref="ConscienceVerdict.Unknown"/> is rejected.</param>
        /// <param name="source">The layer that decided it.</param>
        /// <param name="evidence">Upheld and violated facets, sins and supporting scripture, in their original order.</param>
        /// <param name="affected">The neighbors the action affects. Not null.</param>
        /// <param name="reason">The plain reason for the verdict. Not null or blank.</param>
        /// <param name="lovingAlternative">A loving way to reach the same end, or null when there is none.</param>
        /// <exception cref="ArgumentNullException">A list, an identity or the reason is null.</exception>
        /// <exception cref="ArgumentException">The verdict is <see cref="ConscienceVerdict.Unknown"/> or undefined, or the identity or reason is blank.</exception>
        public ConscienceResult(
            string actionId,
            ConscienceVerdict verdict,
            ConscienceSource source,
            ConscienceEvidence evidence,
            IReadOnlyList<Neighbor> affected,
            string reason,
            string? lovingAlternative)
        {
            ReasoningGuard.NotBlank(actionId, nameof(actionId));
            if (verdict == ConscienceVerdict.Unknown)
            {
                throw new ArgumentException("A result carries a settled verdict, not Unknown.", nameof(verdict));
            }

            if (!Enum.IsDefined(typeof(ConscienceVerdict), verdict))
            {
                throw new ArgumentException("No conscience verdict has value " + (int)verdict + ".", nameof(verdict));
            }

            if (!Enum.IsDefined(typeof(ConscienceSource), source))
            {
                throw new ArgumentException("No conscience source has value " + (int)source + ".", nameof(source));
            }

            ReasoningGuard.NotBlank(reason, nameof(reason));

            ActionId = actionId;
            this.verdict = verdict;
            this.source = source;
            Upheld = ReasoningGuard.CopyOf(evidence.Upheld, nameof(evidence) + "." + nameof(evidence.Upheld));
            Violated = ReasoningGuard.CopyOf(evidence.Violated, nameof(evidence) + "." + nameof(evidence.Violated));
            Sins = ReasoningGuard.CopyOf(evidence.Sins, nameof(evidence) + "." + nameof(evidence.Sins));
            Scripture = ReasoningGuard.CopyOf(evidence.Scripture, nameof(evidence) + "." + nameof(evidence.Scripture));
            Affected = ReasoningGuard.CopyOf(affected, nameof(affected));
            Reason = reason;
            LovingAlternative = lovingAlternative;
        }

        /// <summary>The identity of the action judged.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string ActionId { get; }

        /// <summary>The neighbors the action affects.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public IReadOnlyList<Neighbor> Affected { get; }

        /// <summary>A loving way to reach the same end, or null when there is none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public string? LovingAlternative { get; }

        /// <summary>The plain reason for the verdict.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public string Reason { get; }

        /// <summary>The verses behind the sins and facets named.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public IReadOnlyList<ScriptureReference> Scripture { get; }

        /// <summary>The catalogued sins the action hits.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<SinId> Sins { get; }

        /// <summary>The layer that decided it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public ConscienceSource source { get; }

        /// <summary>The charter facets the action upholds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<CharterFacetId> Upheld { get; }

        /// <summary>The verdict, never <see cref="ConscienceVerdict.Unknown"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public ConscienceVerdict verdict { get; }

        /// <summary>The charter facets the action violates.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<CharterFacetId> Violated { get; }

        /// <inheritdoc/>
        public override string ToString()
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder(nameof(ConscienceResult));
            builder.Append(" { ");
            builder.Append("ActionId = ").Append(ActionId);
            builder.Append(", verdict = ").Append(verdict);
            builder.Append(", source = ").Append(source);
            builder.Append(", Upheld = ").Append(Upheld);
            builder.Append(", Violated = ").Append(Violated);
            builder.Append(", Sins = ").Append(Sins);
            builder.Append(", Scripture = ").Append(Scripture);
            builder.Append(", Affected = ").Append(Affected);
            builder.Append(", Reason = ").Append(Reason);
            builder.Append(", LovingAlternative = ").Append(LovingAlternative);
            return builder.Append(" }").ToString();
        }
    }
}
