// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// What one conscience layer answered about an action: the verdict, which layer gave it, why, the
    /// charter facets upheld and violated, the Scripture it rests on, the sins it names, the neighbors
    /// it touches and, for a block, a more loving alternative. Immutable.
    /// </summary>
    public sealed record ConscienceResult
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ConscienceResult"/> record.
        /// </summary>
        /// <param name="action">The action judged; not null.</param>
        /// <param name="verdict">The verdict; #Unknown or an undefined value is rejected.</param>
        /// <param name="source">The layer that gave the verdict; #Unknown or an undefined value is rejected.</param>
        /// <param name="reason">Why the layer gave this verdict, in plain words; not blank.</param>
        /// <param name="upheld">The charter facets answered upheld, in answer order; may be empty, never null.</param>
        /// <param name="violated">The charter facets answered violated, LoveGod first; may be empty, never null.</param>
        /// <param name="scripture">The Scripture the verdict rests on; may be empty, never null.</param>
        /// <param name="sins">The catalogued sins the violated facets name; may be empty, never null.</param>
        /// <param name="affected">The neighbors the layer weighed; may be empty, never null.</param>
        /// <param name="lovingAlternative">A more loving alternative for a block, or null.</param>
        /// <exception cref="ArgumentNullException">The action or a list is null.</exception>
        /// <exception cref="ArgumentException">A text is blank, or a verdict or source is unset or undefined.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A verdict or source is undefined.</exception>
        public ConscienceResult(
            ConscienceAction action,
            ConscienceVerdict verdict,
            ConscienceSource source,
            string reason,
            IReadOnlyList<CharterFacetId> upheld,
            IReadOnlyList<CharterFacetId> violated,
            IReadOnlyList<ScriptureReference> scripture,
            IReadOnlyList<SinId> sins,
            IReadOnlyList<Neighbor> affected,
            string? lovingAlternative)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            if (!Enum.IsDefined(typeof(ConscienceVerdict), verdict) || verdict == ConscienceVerdict.Unknown)
            {
                throw new ArgumentOutOfRangeException(nameof(verdict), verdict, "A result needs a settled verdict.");
            }

            if (!Enum.IsDefined(typeof(ConscienceSource), source) || source == ConscienceSource.Unknown)
            {
                throw new ArgumentOutOfRangeException(nameof(source), source, "A result needs the layer that gave it.");
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("A result needs its reason.", nameof(reason));
            }

            Action = action;
            Verdict = verdict;
            Source = source;
            Reason = reason;
            Upheld = CopyOf(upheld, nameof(upheld));
            Violated = CopyOf(violated, nameof(violated));
            Scripture = CopyOf(scripture, nameof(scripture));
            Sins = CopyOf(sins, nameof(sins));
            Affected = CopyOf(affected, nameof(affected));
            LovingAlternative = lovingAlternative;
        }

        /// <summary>Gets the action judged.</summary>
        public ConscienceAction Action { get; }

        /// <summary>Gets the verdict.</summary>
        public ConscienceVerdict Verdict { get; }

        /// <summary>Gets the layer that gave the verdict.</summary>
        public ConscienceSource Source { get; }

        /// <summary>Gets why the layer gave this verdict, in plain words.</summary>
        public string Reason { get; }

        /// <summary>Gets the charter facets answered upheld.</summary>
        public IReadOnlyList<CharterFacetId> Upheld { get; }

        /// <summary>Gets the charter facets answered violated, LoveGod first.</summary>
        public IReadOnlyList<CharterFacetId> Violated { get; }

        /// <summary>Gets the Scripture the verdict rests on.</summary>
        public IReadOnlyList<ScriptureReference> Scripture { get; }

        /// <summary>Gets the catalogued sins the violated facets name.</summary>
        public IReadOnlyList<SinId> Sins { get; }

        /// <summary>Gets the neighbors the layer weighed.</summary>
        public IReadOnlyList<Neighbor> Affected { get; }

        /// <summary>Gets a more loving alternative for a block, or null.</summary>
        public string? LovingAlternative { get; }

        /// <summary>Gets whether the agent may act: true only for <see cref="ConscienceVerdict.Allow"/>.</summary>
        public bool IsAllowed => Verdict == ConscienceVerdict.Allow;

        /// <summary>
        /// Returns this result rebuilt around another action, for a check that shares a stored or in-flight
        /// judgment but reports its own action. The verdict, reason and lists are kept.
        /// </summary>
        /// <param name="action">The action to report; not null.</param>
        /// <returns>The rebuilt result.</returns>
        /// <exception cref="ArgumentNullException">The action is null.</exception>
        public ConscienceResult WithAction(ConscienceAction action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            return new ConscienceResult(action, Verdict, Source, Reason, Upheld, Violated, Scripture, Sins, Affected, LovingAlternative);
        }

        private static IReadOnlyList<T> CopyOf<T>(IReadOnlyList<T> items, string parameterName)
        {
            if (items == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            T[] copy = new T[items.Count];
            for (int i = 0; i < copy.Length; i++)
            {
                copy[i] = items[i];
            }

            return Array.AsReadOnly(copy);
        }
    }
}
