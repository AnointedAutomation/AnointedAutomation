// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️


namespace AnointedAutomation.Algorithms.Verification
{
    /// <summary>
    /// What a refuter answered for one finding.
    /// </summary>
    /// <param name="Verdict">The verdict. <see cref="RefutationVerdict.Unknown"/> is treated as untestable.</param>
    /// <param name="Argument">The refuter's reasoning (the rebuttal it tried). Empty or white space makes the finding
    /// untestable.</param>
    /// <param name="BrokenAuxiliary">For <see cref="RefutationVerdict.Weakened"/>, the auxiliary assumption that broke,
    /// exactly as the finding lists it; null for every other verdict.</param>
    public sealed record RefutationResult(RefutationVerdict Verdict, string Argument, string? BrokenAuxiliary);
}
