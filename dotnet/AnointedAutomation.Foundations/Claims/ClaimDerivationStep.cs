// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// One step of the reason an examination reached its verdict: what was checked, against what, and why.
    /// </summary>
    public sealed class ClaimDerivationStep
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ClaimDerivationStep"/> class.
        /// </summary>
        /// <param name="source">The foundational claim or ledger name the step starts from.</param>
        /// <param name="target">The proposition the step touches.</param>
        /// <param name="explanation">The reason for the step.</param>
        public ClaimDerivationStep(string source, string target, string explanation)
        {
            Source = source ?? throw new System.ArgumentNullException(nameof(source));
            Target = target ?? throw new System.ArgumentNullException(nameof(target));
            Explanation = explanation ?? throw new System.ArgumentNullException(nameof(explanation));
        }

        /// <summary>Gets the reason for the step.</summary>
        public string Explanation { get; }

        /// <summary>Gets the foundational claim or ledger name the step starts from.</summary>
        public string Source { get; }

        /// <summary>Gets the proposition the step touches.</summary>
        public string Target { get; }
    }
}
