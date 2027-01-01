// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System.Collections.Generic;
using AnointedAutomation.Foundations;

namespace AnointedAutomation.Concepts.Epistemics
{
    /// <summary>
    /// The engine. Holds foundational claims (the measuring stick) and admitted theological claims
    /// (the theory layer), examines claims against both, and records tensions where traditions
    /// collide. It does not decide theology: contradiction and undecidability are output data,
    /// never errors, and the domain boundaries on foundational claims keep it neutral about
    /// anything that cannot be tested from inside the universe.
    /// </summary>
    /// <remarks>
    /// The examination core is the domain-neutral <see cref="ClaimLedger{TClaim,TFoundation,TProposition}"/> in
    /// <c>AnointedAutomation.Foundations</c>. This class maps its own claim, foundation and proposition types onto
    /// that engine and maps the generic results back, so there is one engine and Concepts builds on it.
    /// </remarks>
    public class EpistemicLedger
    {
        private readonly ClaimLedger<TheologicalClaim, FoundationalClaim, Proposition> ledger;

        /// <summary>
        /// Initializes a new instance of the <see cref="EpistemicLedger"/> class over a set of
        /// foundational claims.
        /// </summary>
        /// <param name="foundations">The hand-curated foundational claims.</param>
        public EpistemicLedger(System.Collections.Generic.IEnumerable<FoundationalClaim> foundations)
        {
            ledger = new ClaimLedger<TheologicalClaim, FoundationalClaim, Proposition>(foundations);
        }

        /// <summary>
        /// All recorded tensions between admitted claims. A tension is a contradiction held as
        /// data: both claims stand, source-tagged, and the disagreement is queryable.
        /// </summary>
        public System.Collections.Generic.IReadOnlyList<Tension> Tensions
        {
            get
            {
                return MapTensions(ledger.Tensions);
            }
        }

        /// <summary>
        /// Examines a claim, records any tensions with already admitted claims, stores the claim,
        /// and returns the examination. Peer collisions create tensions; they never change the
        /// verdict, because a disagreement between two theories falsifies neither.
        /// </summary>
        /// <param name="claim">The claim to admit.</param>
        /// <returns>The examination the claim received.</returns>
        public Examination Admit(TheologicalClaim claim)
        {
            return Map(ledger.Admit(claim));
        }

        /// <summary>
        /// Admitted claims that assert or deny the given proposition.
        /// </summary>
        /// <param name="proposition">The proposition to query.</param>
        /// <returns>The claims touching it, in admission order.</returns>
        public System.Collections.Generic.IReadOnlyList<TheologicalClaim> ClaimsAbout(Proposition proposition)
        {
            return ledger.ClaimsAbout(proposition);
        }

        /// <summary>
        /// Admitted claims from the given source, compared ordinally.
        /// </summary>
        /// <param name="source">The source to query, e.g. "Genesis 1:1".</param>
        /// <returns>The claims from that source, in admission order.</returns>
        public System.Collections.Generic.IReadOnlyList<TheologicalClaim> ClaimsFrom(string source)
        {
            return ledger.ClaimsFrom(source);
        }

        /// <summary>
        /// Examines a claim against the foundational claims. Pure: nothing is stored. Order
        /// encodes the epistemology: foundational collisions first, then the falsifiability
        /// boundary, then support, else undetermined.
        /// </summary>
        /// <param name="claim">The claim to examine.</param>
        /// <returns>The examination, with verdict, standing, confidence, and derivation.</returns>
        public Examination Examine(TheologicalClaim claim)
        {
            return Map(ledger.Examine(claim));
        }

        private static Examination Map(Examination<TheologicalClaim, Proposition> examination)
        {
            System.Collections.Generic.List<DerivationStep> derivation = new System.Collections.Generic.List<DerivationStep>();
            foreach (ClaimDerivationStep step in examination.Derivation)
            {
                derivation.Add(new DerivationStep(step.Source, step.Target, step.Explanation));
            }

            Verdict verdict = examination.Verdict switch
            {
                ClaimVerdict.Consistent => Verdict.Consistent,
                ClaimVerdict.Contradicts => Verdict.Contradicts,
                ClaimVerdict.Unfalsifiable => Verdict.Unfalsifiable,
                _ => Verdict.Undetermined
            };

            return new Examination(examination.Claim, verdict, examination.Confidence, derivation);
        }

        private static IReadOnlyList<Tension> MapTensions(IReadOnlyList<ClaimTension<TheologicalClaim, Proposition>> tensions)
        {
            System.Collections.Generic.List<Tension> mapped = new System.Collections.Generic.List<Tension>(tensions.Count);
            foreach (ClaimTension<TheologicalClaim, Proposition> tension in tensions)
            {
                mapped.Add(new Tension(tension.First, tension.Second, tension.Proposition));
            }

            return mapped;
        }
    }
}
