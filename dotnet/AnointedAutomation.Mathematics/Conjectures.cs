// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System.Collections.Generic;
using AnointedAutomation.Concepts.Epistemics;

namespace AnointedAutomation.Mathematics
{
    /// <summary>
    /// The conjecture catalog: foundational claims with status <see cref="EpistemicStatus.Conjecture"/>
    /// and zero survived falsification weight, because none of them has survived any falsification
    /// at all, only failed refutation attempts and unproven belief. A weight of zero means a
    /// conjecture must never be treated as authority in an <see cref="EpistemicLedger"/>: a claim
    /// resting only on one of these examines as undetermined, never as consistent.
    /// </summary>
    public static class Conjectures
    {
        /// <summary>
        /// The Collatz conjecture: every Collatz sequence, starting from any positive integer,
        /// eventually reaches one.
        /// </summary>
        public static readonly FoundationalClaim Collatz = new FoundationalClaim(
            "Collatz",
            "Every Collatz sequence, starting from any positive integer, eventually reaches one.",
            LawDomain.IntraUniverse,
            new List<Proposition> { UniversalPropositions.CollatzTerminates },
            new List<Proposition>(),
            0.0,
            EpistemicStatus.Conjecture);

        /// <summary>
        /// Goldbach's conjecture: every even integer greater than two is the sum of two primes.
        /// </summary>
        public static readonly FoundationalClaim Goldbach = new FoundationalClaim(
            "Goldbach",
            "Every even integer greater than two is the sum of two primes.",
            LawDomain.IntraUniverse,
            new List<Proposition> { UniversalPropositions.GoldbachHolds },
            new List<Proposition>(),
            0.0,
            EpistemicStatus.Conjecture);

        /// <summary>
        /// The Riemann hypothesis: every nontrivial zero of the Riemann zeta function has real
        /// part one half.
        /// </summary>
        public static readonly FoundationalClaim RiemannHypothesis = new FoundationalClaim(
            "RiemannHypothesis",
            "Every nontrivial zero of the Riemann zeta function has real part one half.",
            LawDomain.IntraUniverse,
            new List<Proposition> { UniversalPropositions.RiemannZerosOnCriticalLine },
            new List<Proposition>(),
            0.0,
            EpistemicStatus.Conjecture);

        /// <summary>Returns the entries in their original catalog order.</summary>
        public static IReadOnlyList<FoundationalClaim> All => Catalog.Entries;

        // Keep list initialization separate from field ordering across partial declarations.
        private static class Catalog
        {
            internal static readonly IReadOnlyList<FoundationalClaim> Entries = new List<FoundationalClaim>
            {
                Collatz,
                Goldbach,
                RiemannHypothesis
            };
        }
    }
}
