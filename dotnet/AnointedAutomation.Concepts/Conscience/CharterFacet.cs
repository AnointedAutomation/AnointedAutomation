// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// One testable trait of the conscience charter: a stable id, the tenet it serves, the verse that
    /// states it, a plain question an agent can answer about a proposed action, the existing
    /// <see cref="Love"/> member that models it (null when no love flag fits), and the virtues and sins
    /// it maps to. Values are checked on construction, so a bad catalog entry fails at type load.
    /// </summary>
    public sealed class CharterFacet
    {
        /// <summary>
        /// Creates a charter facet.
        /// </summary>
        /// <param name="id">The stable id. <see cref="CharterFacetId.Unknown"/> is rejected.</param>
        /// <param name="tenet">The tenet it serves. <see cref="Tenet.Unknown"/> is rejected.</param>
        /// <param name="verse">The verse that states it.</param>
        /// <param name="question">The plain question an agent answers about a proposed action. Not null or blank.</param>
        /// <param name="loveMember">The name of the <see cref="Love"/> bool that models it, or null when none fits.</param>
        /// <param name="virtues">The virtues it upholds. At least one, and every id is catalogued.</param>
        /// <param name="sins">The sins it opposes. May be empty, and every id is catalogued.</param>
        /// <exception cref="ArgumentNullException">The question, the virtue list or the sin list is null.</exception>
        /// <exception cref="ArgumentException">An id, a tenet or a catalogued member is unknown, the question is blank, or the virtue list is empty.</exception>
        public CharterFacet(
            CharterFacetId id,
            Tenet tenet,
            ScriptureReference verse,
            string question,
            string? loveMember,
            VirtueId[] virtues,
            SinId[] sins)
        {
            if (id == CharterFacetId.Unknown)
            {
                throw new ArgumentException("A charter facet needs an id.", nameof(id));
            }

            if (tenet == Tenet.Unknown)
            {
                throw new ArgumentException("A charter facet needs a tenet.", nameof(tenet));
            }

            if (question == null)
            {
                throw new ArgumentNullException(nameof(question));
            }

            if (string.IsNullOrWhiteSpace(question))
            {
                throw new ArgumentException("A charter facet needs a question.", nameof(question));
            }

            if (virtues == null)
            {
                throw new ArgumentNullException(nameof(virtues));
            }

            if (virtues.Length == 0)
            {
                throw new ArgumentException("A charter facet upholds at least one virtue.", nameof(virtues));
            }

            if (sins == null)
            {
                throw new ArgumentNullException(nameof(sins));
            }

            if (loveMember != null && typeof(Love).GetProperty(loveMember) == null)
            {
                throw new ArgumentException("Love has no property named '" + loveMember + "'.", nameof(loveMember));
            }

            ValidateCatalogEntries(virtues, sins);

            this.Id = id;
            this.Tenet = tenet;
            this.Verse = verse;
            this.Question = question;
            this.LoveMember = loveMember;
            this.Virtues = Array.AsReadOnly((VirtueId[])virtues.Clone());
            this.Sins = Array.AsReadOnly((SinId[])sins.Clone());
        }

        /// <summary>The stable id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public CharterFacetId Id { get; }

        /// <summary>The name of the <see cref="Love"/> bool that models it, or null when no love flag fits.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? LoveMember { get; }

        /// <summary>The plain question an agent answers about a proposed action.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Question { get; }

        /// <summary>The sins it opposes.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public IReadOnlyList<SinId> Sins { get; }

        /// <summary>The tenet this facet serves.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public Tenet Tenet { get; }

        /// <summary>The verse that states it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public ScriptureReference Verse { get; }

        /// <summary>The virtues it upholds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<VirtueId> Virtues { get; }

        private static void ValidateCatalogEntries(VirtueId[] virtues, SinId[] sins)
        {
            for (int i = 0; i < virtues.Length; i++)
            {
                if (!VirtueCatalog.TryGet(virtues[i], out _))
                {
                    throw new ArgumentException("No catalogued virtue has id " + (uint)virtues[i] + ".", nameof(virtues));
                }
            }

            for (int i = 0; i < sins.Length; i++)
            {
                if (!SinCatalog.TryGet(sins[i], out _))
                {
                    throw new ArgumentException("No catalogued sin has id " + (uint)sins[i] + ".", nameof(sins));
                }
            }
        }
    }
}
