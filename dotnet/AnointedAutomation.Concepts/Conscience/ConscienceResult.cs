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
        /// <param name="upheld">The charter facets the action upholds. Not null.</param>
        /// <param name="violated">The charter facets the action violates. Not null.</param>
        /// <param name="sins">The catalogued sins the action hits, with their verses on the entry. Not null.</param>
        /// <param name="scripture">The verses behind the sins and facets named. Not null.</param>
        /// <param name="affected">The neighbors the action affects. Not null.</param>
        /// <param name="reason">The plain reason for the verdict. Not null or blank.</param>
        /// <param name="lovingAlternative">A loving way to reach the same end, or null when there is none.</param>
        /// <exception cref="ArgumentNullException">A list, an identity or the reason is null.</exception>
        /// <exception cref="ArgumentException">The verdict is <see cref="ConscienceVerdict.Unknown"/> or undefined, or the identity or reason is blank.</exception>
        public ConscienceResult(
            string actionId,
            ConscienceVerdict verdict,
            ConscienceSource source,
            IReadOnlyList<CharterFacetId> upheld,
            IReadOnlyList<CharterFacetId> violated,
            IReadOnlyList<SinId> sins,
            IReadOnlyList<ScriptureReference> scripture,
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
            Upheld = ReasoningGuard.CopyOf(upheld, nameof(upheld));
            Violated = ReasoningGuard.CopyOf(violated, nameof(violated));
            Sins = ReasoningGuard.CopyOf(sins, nameof(sins));
            Scripture = ReasoningGuard.CopyOf(scripture, nameof(scripture));
            Affected = ReasoningGuard.CopyOf(affected, nameof(affected));
            Reason = reason;
            LovingAlternative = lovingAlternative;
        }

        /// <summary>The identity of the action judged.</summary>
        public string ActionId { get; }

        /// <summary>The verdict, never <see cref="ConscienceVerdict.Unknown"/>.</summary>
        public ConscienceVerdict verdict { get; }

        /// <summary>The layer that decided it.</summary>
        public ConscienceSource source { get; }

        /// <summary>The charter facets the action upholds.</summary>
        public IReadOnlyList<CharterFacetId> Upheld { get; }

        /// <summary>The charter facets the action violates.</summary>
        public IReadOnlyList<CharterFacetId> Violated { get; }

        /// <summary>The catalogued sins the action hits.</summary>
        public IReadOnlyList<SinId> Sins { get; }

        /// <summary>The verses behind the sins and facets named.</summary>
        public IReadOnlyList<ScriptureReference> Scripture { get; }

        /// <summary>The neighbors the action affects.</summary>
        public IReadOnlyList<Neighbor> Affected { get; }

        /// <summary>The plain reason for the verdict.</summary>
        public string Reason { get; }

        /// <summary>A loving way to reach the same end, or null when there is none.</summary>
        public string? LovingAlternative { get; }
    }
}
