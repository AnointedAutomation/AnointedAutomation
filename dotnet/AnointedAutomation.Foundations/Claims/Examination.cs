// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// The result of examining a claim: the claim, its verdict, its standing confidence, and the derivation that
    /// led there.
    /// </summary>
    /// <typeparam name="TClaim">The claim type.</typeparam>
    /// <typeparam name="TProposition">The proposition vocabulary.</typeparam>
    public sealed class Examination<TClaim, TProposition>
        where TClaim : class, IClaim<TProposition>
        where TProposition : class, IProposition
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Examination{TClaim,TProposition}"/> class.
        /// </summary>
        /// <param name="claim">The examined claim.</param>
        /// <param name="verdict">The verdict.</param>
        /// <param name="confidence">The standing confidence, 0.0 to 1.0.</param>
        /// <param name="derivation">The derivation steps, in order.</param>
        public Examination(TClaim claim, ClaimVerdict verdict, double confidence, System.Collections.Generic.IReadOnlyList<ClaimDerivationStep> derivation)
        {
            Claim = claim ?? throw new System.ArgumentNullException(nameof(claim));
            Verdict = verdict;
            Confidence = confidence;
            Derivation = derivation ?? throw new System.ArgumentNullException(nameof(derivation));
        }

        /// <summary>Gets the examined claim.</summary>
        public TClaim Claim { get; }

        /// <summary>Gets the standing confidence, 0.0 to 1.0.</summary>
        public double Confidence { get; }

        /// <summary>Gets the derivation steps, in order.</summary>
        public System.Collections.Generic.IReadOnlyList<ClaimDerivationStep> Derivation { get; }

        /// <summary>Gets the verdict.</summary>
        public ClaimVerdict Verdict { get; }
    }
}
