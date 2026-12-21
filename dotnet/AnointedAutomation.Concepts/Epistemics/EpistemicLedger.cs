// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System.Linq;

namespace AnointedAutomation.Concepts.Epistemics
{
    /// <summary>
    /// The engine. Holds foundational claims (the measuring stick) and admitted theological claims
    /// (the theory layer), examines claims against both, and records tensions where traditions
    /// collide. It does not decide theology: contradiction and undecidability are output data,
    /// never errors, and the domain boundaries on foundational claims keep it neutral about
    /// anything that cannot be tested from inside the universe.
    /// </summary>
    public class EpistemicLedger
    {
        private readonly System.Collections.Generic.List<TheologicalClaim> admitted;

        private readonly System.Collections.Generic.List<FoundationalClaim> foundations;
        private readonly System.Collections.Generic.List<Tension> tensions;
        /// <summary>
        /// Initializes a new instance of the <see cref="EpistemicLedger"/> class over a set of
        /// foundational claims.
        /// </summary>
        /// <param name="foundations">The hand-curated foundational claims.</param>
        public EpistemicLedger(System.Collections.Generic.IEnumerable<FoundationalClaim> foundations)
        {
            if (foundations == null)
            {
                throw new System.ArgumentNullException(nameof(foundations));
            }

            this.foundations = new System.Collections.Generic.List<FoundationalClaim>();
            System.Collections.Generic.HashSet<string> names =
                new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
            foreach (FoundationalClaim foundation in foundations)
            {
                if (!names.Add(foundation.Name))
                {
                    throw new System.ArgumentException(
                        "Duplicate foundational claim name: " + foundation.Name,
                        nameof(foundations));
                }

                this.foundations.Add(foundation);
            }

            admitted = new System.Collections.Generic.List<TheologicalClaim>();
            tensions = new System.Collections.Generic.List<Tension>();
        }

        /// <summary>
        /// All recorded tensions between admitted claims. A tension is a contradiction held as
        /// data: both claims stand, source-tagged, and the disagreement is queryable.
        /// </summary>
        public System.Collections.Generic.IReadOnlyList<Tension> Tensions
        {
            get
            {
                return tensions;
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
            Examination examination = Examine(claim);

            System.Collections.Generic.List<Proposition> touched =
                new System.Collections.Generic.List<Proposition>(claim.Asserts);
            touched.AddRange(claim.Denies);
            foreach (TheologicalClaim peer in admitted)
            {
                foreach (Proposition proposition in touched)
                {
                    bool collision =
                        (claim.AssertsProposition(proposition) && peer.DeniesProposition(proposition))
                        || (claim.DeniesProposition(proposition) && peer.AssertsProposition(proposition));
                    if (collision)
                    {
                        tensions.Add(new Tension(peer, claim, proposition));
                    }
                }
            }

            admitted.Add(claim);
            return examination;
        }

        /// <summary>
        /// Admitted claims that assert or deny the given proposition.
        /// </summary>
        /// <param name="proposition">The proposition to query.</param>
        /// <returns>The claims touching it, in admission order.</returns>
        public System.Collections.Generic.IReadOnlyList<TheologicalClaim> ClaimsAbout(Proposition proposition)
        {
            if (proposition == null)
            {
                throw new System.ArgumentNullException(nameof(proposition));
            }

            return admitted.Where(claim => claim.AssertsProposition(proposition) || claim.DeniesProposition(proposition)).ToList();
        }

        /// <summary>
        /// Admitted claims from the given source, compared ordinally.
        /// </summary>
        /// <param name="source">The source to query, e.g. "Genesis 1:1".</param>
        /// <returns>The claims from that source, in admission order.</returns>
        public System.Collections.Generic.IReadOnlyList<TheologicalClaim> ClaimsFrom(string source)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                throw new System.ArgumentException("A source is required.", nameof(source));
            }

            return admitted.Where(claim => claim.Source.Equals(source, System.StringComparison.Ordinal)).ToList();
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
            if (claim == null)
            {
                throw new System.ArgumentNullException(nameof(claim));
            }

            System.Collections.Generic.List<DerivationStep> derivation =
                new System.Collections.Generic.List<DerivationStep>();
            System.Collections.Generic.List<Proposition> touched =
                new System.Collections.Generic.List<Proposition>(claim.Asserts);
            touched.AddRange(claim.Denies);

            // 1. Foundational check: collisions with the measuring stick, honoring domains.
            Examination? contradiction = ExamineFoundations(claim, touched, derivation);
            if (contradiction != null)
            {
                return contradiction;
            }

            // 2. Falsifiability boundary: if nothing the claim touches can ever be observed from
            // inside the universe, the honest verdict is unfalsifiable, symmetrically for all
            // traditions.
            if (!touched.Any(proposition => proposition.Testability == Testability.EmpiricallyTestable))
            {
                derivation.Add(new DerivationStep(
                    "Ledger",
                    touched[0].Name,
                    "unfalsifiable from inside the universe"));
                return new Examination(claim, Verdict.Unfalsifiable, claim.Confidence, derivation);
            }

            // 3. Support: an applicable foundational claim agreeing with the claim.
            Examination? support = ExamineSupport(claim, touched, derivation);
            if (support != null)
            {
                return support;
            }

            // 4. Testable in principle, but nothing on the ledger bears on it.
            derivation.Add(new DerivationStep(
                "Ledger",
                touched[0].Name,
                "no applicable foundational claim bears on it"));
            return new Examination(claim, Verdict.Undetermined, claim.Confidence, derivation);
        }

        private static bool Agrees(TheologicalClaim claim, FoundationalClaim foundation, Proposition proposition)
        {
            return (claim.AssertsProposition(proposition) && foundation.AssertsProposition(proposition))
                || (claim.DeniesProposition(proposition) && foundation.DeniesProposition(proposition));
        }

        private static bool Collides(TheologicalClaim claim, FoundationalClaim foundation, Proposition proposition)
        {
            return (claim.AssertsProposition(proposition) && foundation.DeniesProposition(proposition))
                || (claim.DeniesProposition(proposition) && foundation.AssertsProposition(proposition));
        }

        private Examination? ExamineFoundations(
            TheologicalClaim claim,
            System.Collections.Generic.List<Proposition> touched,
            System.Collections.Generic.List<DerivationStep> derivation)
        {
            foreach (Proposition proposition in touched)
            {
                foreach (FoundationalClaim foundation in foundations)
                {
                    if (IsDomainSkipped(foundation, proposition))
                    {
                        RecordDomainSkip(foundation, proposition, derivation);
                        continue;
                    }

                    if (Collides(claim, foundation, proposition))
                    {
                        derivation.Add(new DerivationStep(
                            foundation.Name,
                            proposition.Name,
                            "collision: the claim and the foundational claim cannot both stand"));
                        double contradictionConfidence = System.Math.Min(
                            claim.Confidence, foundation.SurvivedFalsificationWeight);
                        return new Examination(
                            claim, Verdict.Contradicts, contradictionConfidence, derivation);
                    }
                }
            }

            return null;
        }

        private Examination? ExamineSupport(
            TheologicalClaim claim,
            System.Collections.Generic.List<Proposition> touched,
            System.Collections.Generic.List<DerivationStep> derivation)
        {
            foreach (Proposition proposition in touched)
            {
                foreach (FoundationalClaim foundation in foundations)
                {
                    // A foundational claim with zero survived-falsification weight (an unproven
                    // conjecture) has no strength to lend; agreement with it is not support.
                    if (IsDomainSkipped(foundation, proposition) || foundation.SurvivedFalsificationWeight == 0.0)
                    {
                        continue;
                    }

                    if (Agrees(claim, foundation, proposition))
                    {
                        derivation.Add(new DerivationStep(
                            foundation.Name,
                            proposition.Name,
                            "support: the foundational claim agrees"));
                        double supportConfidence = System.Math.Min(
                            claim.Confidence, foundation.SurvivedFalsificationWeight);
                        return new Examination(
                            claim, Verdict.Consistent, supportConfidence, derivation);
                    }
                }
            }

            return null;
        }

        private static bool IsDomainSkipped(FoundationalClaim foundation, Proposition proposition)
        {
            return foundation.Domain == LawDomain.IntraUniverse
                && proposition.Testability == Testability.BeyondObservation;
        }

        private static void RecordDomainSkip(
            FoundationalClaim foundation,
            Proposition proposition,
            System.Collections.Generic.List<DerivationStep> derivation)
        {
            if (foundation.AssertsProposition(proposition) || foundation.DeniesProposition(proposition))
            {
                derivation.Add(new DerivationStep(
                    foundation.Name,
                    proposition.Name,
                    "domain skip: intra-universe authority does not reach beyond observation"));
            }
        }
    }
}
