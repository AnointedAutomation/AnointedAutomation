// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️


using System.Collections.Generic;

namespace AnointedAutomation.Algorithms.Verification
{
    /// <summary>
    /// The findings of one run, split by verdict. Each list keeps the input order. Act only on <see cref="Survivors"/>.
    /// </summary>
    /// <typeparam name="TFinding">The finding type.</typeparam>
    /// <param name="Survivors">Findings the refuter failed to refute. The only ones to act on.</param>
    /// <param name="Refuted">Findings that were refuted, by the refuter, by the statistical test, or by too many
    /// auxiliary rescues.</param>
    /// <param name="Weakened">Findings where only an auxiliary assumption broke.</param>
    /// <param name="Untestable">Findings whose test could not run or gave no usable answer.</param>
    public sealed record FindThenRefuteResult<TFinding>(
        IReadOnlyList<VerifiedFinding<TFinding>> Survivors,
        IReadOnlyList<VerifiedFinding<TFinding>> Refuted,
        IReadOnlyList<VerifiedFinding<TFinding>> Weakened,
        IReadOnlyList<VerifiedFinding<TFinding>> Untestable)
        where TFinding : Finding;
}
