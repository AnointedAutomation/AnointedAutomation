// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Linq;

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// A domain-neutral ledger of foundational claims and admitted claims. It is the claim-examination core
    /// generalized from <c>AnointedAutomation.Concepts.Epistemics.EpistemicLedger</c>: callers supply their own
    /// claim, foundation and proposition types, and the ledger applies the same epistemology order
    /// (foundational collisions, then the falsifiability boundary, then support, else undetermined).
    /// </summary>
    /// <typeparam name="TClaim">The claim type.</typeparam>
    /// <typeparam name="TFoundation">The foundational claim type.</typeparam>
    /// <typeparam name="TProposition">The proposition vocabulary.</typeparam>
    public sealed class ClaimLedger<TClaim, TFoundation, TProposition>
        where TClaim : class, IClaim<TProposition>
        where TFoundation : class, IFoundationalClaim<TProposition>
        where TProposition : class, IProposition
    {
        private readonly System.Collections.Generic.List<TClaim> admitted;
        private readonly System.Collections.Generic.List<TFoundation> foundations;
        private readonly System.Collections.Generic.List<ClaimTension<TClaim, TProposition>> tensions;

        /// <summary>
        /// Initializes a new instance of the <see cref="ClaimLedger{TClaim,TFoundation,TProposition}"/> class with the given foundational claims.
        /// </summary>
        /// <param name="foundations">The foundational claims to examine against.</param>
        public ClaimLedger(System.Collections.Generic.IEnumerable<TFoundation> foundations)
        {
            if (foundations == null)
            {
                throw new System.ArgumentNullException(nameof(foundations));
            }

            this.foundations = new System.Collections.Generic.List<TFoundation>(foundations);
            System.Collections.Generic.List<System.Linq.IGrouping<string, TFoundation>> duplicates = this.foundations
                .GroupBy(foundation => foundation.Name, System.StringComparer.Ordinal)
                .Where(group => group.Count() > 1)
                .ToList();
            if (duplicates.Count > 0)
            {
                TFoundation duplicate = duplicates[0].First();
                throw new System.ArgumentException("Duplicate foundational claim name: " + duplicate.Name, nameof(foundations));
            }

            admitted = new System.Collections.Generic.List<TClaim>();
            tensions = new System.Collections.Generic.List<ClaimTension<TClaim, TProposition>>();
        }

        /// <summary>Gets the admitted claims in admission order.</summary>
        public System.Collections.Generic.IReadOnlyList<TClaim> AdmittedClaims => admitted;

        /// <summary>Gets the foundational claims in ledger order.</summary>
        public System.Collections.Generic.IReadOnlyList<TFoundation> Foundations => foundations;

        /// <summary>Gets the tensions between admitted claims, in the order they were recorded.</summary>
        public System.Collections.Generic.IReadOnlyList<ClaimTension<TClaim, TProposition>> Tensions => tensions;

        /// <summary>
        /// Examines a claim, records any tensions with already admitted claims, stores the claim, and returns the
        /// examination. Peer collisions create tensions; they never change the verdict, because a disagreement
        /// between two theories falsifies neither.
        /// </summary>
        /// <param name="claim">The claim to admit.</param>
        /// <returns>The examination the claim received.</returns>
        public Examination<TClaim, TProposition> Admit(TClaim claim)
        {
            if (claim == null)
            {
                throw new System.ArgumentNullException(nameof(claim));
            }

            Examination<TClaim, TProposition> examination = Examine(claim);

            System.Collections.Generic.List<TProposition> touched = new System.Collections.Generic.List<TProposition>(claim.Asserts);
            touched.AddRange(claim.Denies);
            tensions.AddRange(
                admitted.SelectMany(
                    peer => touched.Where(
                        proposition =>
                            (claim.AssertsProposition(proposition) && peer.DeniesProposition(proposition))
                            || (claim.DeniesProposition(proposition) && peer.AssertsProposition(proposition)))
                    .Select(proposition => new ClaimTension<TClaim, TProposition>(peer, claim, proposition))));

            admitted.Add(claim);
            return examination;
        }

        /// <summary>
        /// Gets the admitted claims that assert or deny the given proposition.
        /// </summary>
        /// <param name="proposition">The proposition to query.</param>
        /// <returns>The claims touching it, in admission order.</returns>
        public System.Collections.Generic.IReadOnlyList<TClaim> ClaimsAbout(TProposition proposition)
        {
            if (proposition == null)
            {
                throw new System.ArgumentNullException(nameof(proposition));
            }

            return admitted.Where(claim => claim.AssertsProposition(proposition) || claim.DeniesProposition(proposition)).ToList();
        }

        /// <summary>
        /// Gets the admitted claims from the given source, compared ordinally.
        /// </summary>
        /// <param name="source">The source to query, for example "Genesis 1:1".</param>
        /// <returns>The claims from that source, in admission order.</returns>
        public System.Collections.Generic.IReadOnlyList<TClaim> ClaimsFrom(string source)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                throw new System.ArgumentException("A source is required.", nameof(source));
            }

            return admitted.Where(claim => string.Equals(claim.Source, source, System.StringComparison.Ordinal)).ToList();
        }

        /// <summary>
        /// Examines a claim against the foundational claims. Pure: nothing is stored. Order encodes the
        /// epistemology: foundational collisions first, then the falsifiability boundary, then support, else
        /// undetermined.
        /// </summary>
        /// <param name="claim">The claim to examine.</param>
        /// <returns>The examination, with verdict, confidence, and derivation.</returns>
        public Examination<TClaim, TProposition> Examine(TClaim claim)
        {
            if (claim == null)
            {
                throw new System.ArgumentNullException(nameof(claim));
            }

            System.Collections.Generic.List<ClaimDerivationStep> derivation = new System.Collections.Generic.List<ClaimDerivationStep>();
            System.Collections.Generic.List<TProposition> touched = new System.Collections.Generic.List<TProposition>(claim.Asserts);
            touched.AddRange(claim.Denies);

            // 1. Foundational check: collisions with the measuring stick, honoring domains.
            foreach (TProposition proposition in touched)
            {
                Examination<TClaim, TProposition>? result = FindCollision(claim, proposition, derivation);
                if (result != null)
                {
                    return result;
                }
            }

            // 2. Falsifiability boundary: if nothing the claim touches can ever be observed from inside the
            // universe, the honest verdict is unfalsifiable, symmetrically for all traditions.
            bool anyTestable = false;
            foreach (TProposition proposition in touched)
            {
                if (proposition.IsEmpiricallyTestable)
                {
                    anyTestable = true;
                    break;
                }
            }

            if (!anyTestable)
            {
                derivation.Add(new ClaimDerivationStep("Ledger", touched[0].Id, "unfalsifiable from inside the universe"));
                return new Examination<TClaim, TProposition>(claim, ClaimVerdict.Unfalsifiable, claim.Confidence, derivation);
            }

            // 3. Support: an applicable foundational claim agreeing with the claim.
            foreach (TProposition proposition in touched)
            {
                Examination<TClaim, TProposition>? result = FindSupport(claim, proposition, derivation);
                if (result != null)
                {
                    return result;
                }
            }

            // 4. Testable in principle, but nothing on the ledger bears on it.
            derivation.Add(new ClaimDerivationStep("Ledger", touched[0].Id, "no applicable foundational claim bears on it"));
            return new Examination<TClaim, TProposition>(claim, ClaimVerdict.Undetermined, claim.Confidence, derivation);
        }

        private Examination<TClaim, TProposition>? FindCollision(
            TClaim claim,
            TProposition proposition,
            System.Collections.Generic.List<ClaimDerivationStep> derivation)
        {
            foreach (TFoundation foundation in foundations)
            {
                if (foundation.IsIntraUniverse && !proposition.IsEmpiricallyTestable)
                {
                    if (foundation.AssertsProposition(proposition) || foundation.DeniesProposition(proposition))
                    {
                        derivation.Add(new ClaimDerivationStep(
                            foundation.Name,
                            proposition.Id,
                            "domain skip: intra-universe authority does not reach beyond observation"));
                    }

                    continue;
                }

                bool collision =
                    (claim.AssertsProposition(proposition) && foundation.DeniesProposition(proposition))
                    || (claim.DeniesProposition(proposition) && foundation.AssertsProposition(proposition));
                if (collision)
                {
                    derivation.Add(new ClaimDerivationStep(
                        foundation.Name,
                        proposition.Id,
                        "collision: the claim and the foundational claim cannot both stand"));
                    double contradictionConfidence = System.Math.Min(claim.Confidence, foundation.SurvivedFalsificationWeight);
                    return new Examination<TClaim, TProposition>(claim, ClaimVerdict.Contradicts, contradictionConfidence, derivation);
                }
            }

            return null;
        }

        private Examination<TClaim, TProposition>? FindSupport(
            TClaim claim,
            TProposition proposition,
            System.Collections.Generic.List<ClaimDerivationStep> derivation)
        {
            foreach (TFoundation foundation in foundations)
            {
                if (foundation.IsIntraUniverse && !proposition.IsEmpiricallyTestable)
                {
                    continue;
                }

                // A foundational claim with zero survived-falsification weight (an unproven conjecture) has no
                // strength to lend; agreement with it is not support.
                if (foundation.SurvivedFalsificationWeight == 0.0)
                {
                    continue;
                }

                bool support =
                    (claim.AssertsProposition(proposition) && foundation.AssertsProposition(proposition))
                    || (claim.DeniesProposition(proposition) && foundation.DeniesProposition(proposition));
                if (support)
                {
                    derivation.Add(new ClaimDerivationStep(
                        foundation.Name,
                        proposition.Id,
                        "support: the foundational claim agrees"));
                    double supportConfidence = System.Math.Min(claim.Confidence, foundation.SurvivedFalsificationWeight);
                    return new Examination<TClaim, TProposition>(claim, ClaimVerdict.Consistent, supportConfidence, derivation);
                }
            }

            return null;
        }
    }
}
