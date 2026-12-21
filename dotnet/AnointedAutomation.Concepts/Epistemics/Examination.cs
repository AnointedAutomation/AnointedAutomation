// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using AnointedAutomation.Concepts.Reasoning;

namespace AnointedAutomation.Concepts.Epistemics
{
    /// <summary>
    /// The result of examining one claim: a verdict, its three-valued standing, the confidence it
    /// was reached with (a conclusion is only as strong as its weakest premise), and the derivation
    /// showing its work.
    /// </summary>
    public class Examination
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Examination"/> class.
        /// </summary>
        /// <param name="claim">The claim that was examined.</param>
        /// <param name="verdict">The verdict reached.</param>
        /// <param name="confidence">Minimum confidence along the derivation chain, 0.0 to 1.0.</param>
        /// <param name="derivation">The ordered steps that produced the verdict.</param>
        public Examination(
            TheologicalClaim claim,
            Verdict verdict,
            double confidence,
            System.Collections.Generic.IReadOnlyList<DerivationStep> derivation)
        {
            if (claim == null)
            {
                throw new System.ArgumentNullException(nameof(claim));
            }

            if (derivation == null)
            {
                throw new System.ArgumentNullException(nameof(derivation));
            }

            if (confidence < 0.0 || confidence > 1.0)
            {
                throw new System.ArgumentOutOfRangeException(
                    nameof(confidence),
                    "Confidence must be between 0.0 and 1.0.");
            }

            Claim = claim;
            Verdict = verdict;
            Confidence = confidence;
            Derivation = derivation;
        }

        /// <summary>
        /// The claim that was examined.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public TheologicalClaim Claim
        {
            get;
        }

        /// <summary>
        /// Minimum confidence along the derivation chain, 0.0 to 1.0.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public double Confidence
        {
            get;
        }

        /// <summary>
        /// The ordered steps that produced the verdict, including recorded domain skips.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public System.Collections.Generic.IReadOnlyList<DerivationStep> Derivation
        {
            get;
        }

        /// <summary>
        /// The three-valued standing of the claim. Consistent leans true (provisional, like every
        /// scientific claim), Contradicts is false relative to the current unfalsified set, and
        /// both Unfalsifiable and Undetermined map to <see cref="TruthValue.Unknown"/>. Unknown is
        /// never defaulted away to False.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public TruthValue Standing
        {
            get
            {
                switch (Verdict)
                {
                    case Verdict.Consistent:
                        return TruthValue.True;
                    case Verdict.Contradicts:
                        return TruthValue.False;
                    case Verdict.Unfalsifiable:
                    case Verdict.Undetermined:
                        return TruthValue.Unknown;
                    default:
                        throw new System.InvalidOperationException(
                            "Verdict " + Verdict + " has no truth-value mapping.");
                }
            }
        }

        /// <summary>
        /// The verdict reached.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public Verdict Verdict
        {
            get;
        }
    }
}
