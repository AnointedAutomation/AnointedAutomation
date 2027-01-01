// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️


namespace AnointedAutomation.Algorithms.Verification
{
    /// <summary>
    /// One finding with its final verdict: the claim, evidence and warrant it carries plus the rebuttal that was tried
    /// (Toulmin; McNeill and Krajcik).
    /// </summary>
    /// <typeparam name="TFinding">The finding type.</typeparam>
    /// <param name="Finding">The finding.</param>
    /// <param name="Verdict">The final verdict.</param>
    /// <param name="Argument">The rebuttal that was tried and why it gave this verdict.</param>
    public sealed record VerifiedFinding<TFinding>(TFinding Finding, RefutationVerdict Verdict, string Argument)
        where TFinding : Finding
    {
        /// <summary>Gets the exception the refuter threw, or null when it answered.</summary>
        public System.Exception? Error { get; init; }
    }
}
