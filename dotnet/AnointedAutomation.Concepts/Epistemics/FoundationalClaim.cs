// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System.Linq;
using AnointedAutomation.Foundations;

namespace AnointedAutomation.Concepts.Epistemics
{
    /// <summary>
    /// The measuring stick of the ledger. Not an ontologically special "law": every foundational
    /// claim began as an assumption someone was willing to have proven wrong, so it is falsifiable
    /// by definition and functions as bedrock only by the weight of falsification it has survived.
    /// Examples: non-contradiction, causality, conservation of energy, entropy.
    /// </summary>
    public class FoundationalClaim : IFoundationalClaim<Proposition>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="FoundationalClaim"/> class.
        /// </summary>
        /// <param name="name">Unique name, e.g. "ConservationOfEnergy".</param>
        /// <param name="statement">The claim in plain words.</param>
        /// <param name="domain">Where the claim has authority.</param>
        /// <param name="asserts">Propositions the claim asserts.</param>
        /// <param name="denies">Propositions the claim denies.</param>
        /// <param name="survivedFalsificationWeight">How much testing it has survived, 0.0 to 1.0.</param>
        public FoundationalClaim(
            string name,
            string statement,
            LawDomain domain,
            System.Collections.Generic.IEnumerable<Proposition> asserts,
            System.Collections.Generic.IEnumerable<Proposition> denies,
            double survivedFalsificationWeight)
            : this(name, statement, domain, asserts, denies, survivedFalsificationWeight, EpistemicStatus.Law)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="FoundationalClaim"/> class.
        /// </summary>
        /// <param name="name">Unique name, e.g. "ConservationOfEnergy".</param>
        /// <param name="statement">The claim in plain words.</param>
        /// <param name="domain">Where the claim has authority.</param>
        /// <param name="asserts">Propositions the claim asserts.</param>
        /// <param name="denies">Propositions the claim denies.</param>
        /// <param name="survivedFalsificationWeight">How much testing it has survived, 0.0 to 1.0.</param>
        /// <param name="status">How settled the claim is.</param>
        public FoundationalClaim(
            string name,
            string statement,
            LawDomain domain,
            System.Collections.Generic.IEnumerable<Proposition> asserts,
            System.Collections.Generic.IEnumerable<Proposition> denies,
            double survivedFalsificationWeight,
            EpistemicStatus status)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new System.ArgumentException("A foundational claim requires a name.", nameof(name));
            }

            if (statement == null)
            {
                throw new System.ArgumentNullException(nameof(statement));
            }

            if (asserts == null)
            {
                throw new System.ArgumentNullException(nameof(asserts));
            }

            if (denies == null)
            {
                throw new System.ArgumentNullException(nameof(denies));
            }

            if (survivedFalsificationWeight < 0.0 || survivedFalsificationWeight > 1.0)
            {
                throw new System.ArgumentOutOfRangeException(
                    nameof(survivedFalsificationWeight),
                    "Survived-falsification weight must be between 0.0 and 1.0.");
            }

            System.Collections.Generic.List<Proposition> assertList =
                new System.Collections.Generic.List<Proposition>(asserts);
            System.Collections.Generic.List<Proposition> denyList =
                new System.Collections.Generic.List<Proposition>(denies);

            if (assertList.Count == 0 && denyList.Count == 0)
            {
                throw new System.ArgumentException(
                    "A foundational claim must assert or deny at least one proposition.",
                    nameof(asserts));
            }

            Name = name;
            Statement = statement;
            Domain = domain;
            Asserts = assertList;
            Denies = denyList;
            SurvivedFalsificationWeight = survivedFalsificationWeight;
            Status = status;
        }

        /// <summary>
        /// Propositions the claim asserts.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public System.Collections.Generic.IReadOnlyCollection<Proposition> Asserts
        {
            get;
        }

        /// <summary>
        /// Propositions the claim denies.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public System.Collections.Generic.IReadOnlyCollection<Proposition> Denies
        {
            get;
        }

        /// <summary>
        /// Where the claim has authority.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public LawDomain Domain
        {
            get;
        }

        /// <summary>
        /// Always true. An unfalsifiable foundational claim would be a decree, not science; the
        /// faith step at the root of the method is explicit in the model.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool Falsifiable { get; } = true;

        /// <summary>
        /// Gets whether the foundation is limited to what can be observed from inside the universe, so it does
        /// not bear on beyond-observation propositions.
        /// </summary>
        public bool IsIntraUniverse => Domain == LawDomain.IntraUniverse;

        /// <summary>
        /// Unique name of the foundational claim.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name
        {
            get;
        }

        /// <summary>
        /// The claim in plain words.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Statement
        {
            get;
        }

        /// <summary>
        /// How settled this claim is: bedrock law, contested theory, or unproven conjecture.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public EpistemicStatus Status
        {
            get;
        }

        /// <summary>
        /// How much falsification the claim has survived, 0.0 to 1.0. This weight, not type-level
        /// specialness, is why it functions as bedrock.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public double SurvivedFalsificationWeight
        {
            get;
        }

        /// <summary>
        /// Whether this claim asserts the given proposition (by vocabulary name).
        /// </summary>
        /// <param name="proposition">The proposition to look for.</param>
        /// <returns>True when the proposition is asserted.</returns>
        public bool AssertsProposition(Proposition proposition)
        {
            if (proposition == null)
            {
                throw new System.ArgumentNullException(nameof(proposition));
            }

            return Contains(Asserts, proposition);
        }

        /// <summary>
        /// Whether this claim denies the given proposition (by vocabulary name).
        /// </summary>
        /// <param name="proposition">The proposition to look for.</param>
        /// <returns>True when the proposition is denied.</returns>
        public bool DeniesProposition(Proposition proposition)
        {
            if (proposition == null)
            {
                throw new System.ArgumentNullException(nameof(proposition));
            }

            return Contains(Denies, proposition);
        }

        private static bool Contains(
            System.Collections.Generic.IReadOnlyCollection<Proposition> propositions,
            Proposition proposition)
        {
            return propositions.Any(candidate => candidate.Equals(proposition));
        }
    }
}
