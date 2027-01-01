// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// Grounds assumptions against the theory catalog: an assumption links to theories,
    /// the links are checked against the catalog, and the boundary of the domain is checked.
    /// </summary>
    /// <remarks>
    /// Contradiction and undecidability are output data, never exceptions.
    /// </remarks>
    public sealed class GroundingLedger
    {
        private readonly IReadOnlyList<Theory> theories;

        /// <summary>
        /// Creates the ledger over the curated catalog.
        /// </summary>
        public GroundingLedger()
            : this(TheoryCatalog.All)
        {
        }

        /// <summary>
        /// Creates the ledger over the given theories.
        /// </summary>
        /// <param name="theories">The theories the assumptions link to.</param>
        /// <exception cref="ArgumentNullException"><paramref name="theories"/> is null.</exception>
        /// <exception cref="InvalidOperationException">Two theories share an id.</exception>
        public GroundingLedger(IReadOnlyList<Theory> theories)
        {
            if (theories == null)
            {
                throw new ArgumentNullException(nameof(theories));
            }

            List<Theory> unique = new List<Theory>();
            System.Collections.Generic.HashSet<string> ids =
                new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach (Theory theory in theories)
            {
                if (!ids.Add(theory.Id))
                {
                    throw new InvalidOperationException("Duplicate theory id '" + theory.Id + "'.");
                }

                unique.Add(theory);
            }

            this.theories = unique.ToArray();
        }

        /// <summary>Gets the theories the ledger grounds against.</summary>
        public IReadOnlyList<Theory> Theories
        {
            get { return theories; }
        }

        /// <summary>
        /// Grounds one assumption: the linked theory ids are resolved against the catalog,
        /// and the assumption's domain is checked against the boundary of the linked theories.
        /// </summary>
        /// <param name="assumption">The assumption to ground.</param>
        /// <returns>The verdict, with the derivation steps.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="assumption"/> is null.</exception>
        public Grounding Ground(Assumption assumption)
        {
            if (assumption == null)
            {
                throw new ArgumentNullException(nameof(assumption));
            }

            List<string> derivation = new List<string>();
            if (assumption.TheoryIds.Count == 0)
            {
                derivation.Add("The assumption '" + assumption.Id + "' links to no theory.");
                return new Grounding(GroundingVerdict.Ungrounded, derivation);
            }

            List<Theory> linked = new List<Theory>();
            foreach (string theoryId in assumption.TheoryIds)
            {
                Theory? theory = Find(theoryId);
                if (theory == null)
                {
                    derivation.Add("Theory '" + theoryId + "' is not in the catalog.");
                    return new Grounding(GroundingVerdict.Ungrounded, derivation);
                }

                linked.Add(theory);
            }

            if (assumption.Domain != null && !IsInDomain(assumption.Domain, linked))
            {
                derivation.Add(
                    "The domain '" + assumption.Domain + "' is outside every linked theory's domain.");
                return new Grounding(GroundingVerdict.Contradicted, derivation);
            }

            foreach (Theory theory in linked)
            {
                derivation.Add("Theory '" + theory.Id + "' grounds the assumption '" + assumption.Id + "'.");
            }

            return new Grounding(GroundingVerdict.Grounded, derivation);
        }

        /// <summary>
        /// Finds one theory by id in this ledger. The match is ordinal and case-sensitive.
        /// </summary>
        /// <param name="id">The theory id.</param>
        /// <returns>The theory, or null when no theory has that id.</returns>
        private Theory? Find(string id)
        {
            foreach (Theory theory in theories)
            {
                if (string.Equals(theory.Id, id, StringComparison.Ordinal))
                {
                    return theory;
                }
            }

            return null;
        }

        /// <summary>
        /// Tells whether the domain is covered by one of the theories' domains: equal, or a
        /// sub-domain of the theory's domain.
        /// </summary>
        /// <param name="domain">The domain to check.</param>
        /// <param name="linked">The theories the assumption links to.</param>
        /// <returns>True when a linked theory's domain covers the domain.</returns>
        private static bool IsInDomain(string domain, List<Theory> linked)
        {
            foreach (Theory theory in linked)
            {
                if (string.Equals(theory.Domain, domain, StringComparison.Ordinal))
                {
                    return true;
                }

                if (domain.StartsWith(theory.Domain + ".", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
