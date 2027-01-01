// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️


namespace AnointedAutomation.Algorithms.Verification
{
    /// <summary>
    /// The outcome of trying to refute one finding. Only <see cref="Survived"/> lets a caller act.
    /// </summary>
    public enum RefutationVerdict
    {
        /// <summary>Not determined. Never acted on; the pipeline treats a refuter that answers it as untestable.</summary>
        Unknown = 0,

        /// <summary>The refutation test ran and failed to refute the core claim (Popper: the claim survived a real test).</summary>
        Survived = 1,

        /// <summary>The refutation test ran and refuted the core claim.</summary>
        Refuted = 2,

        /// <summary>Only an auxiliary assumption was broken, not the core claim (Lakatos). Reported, never acted on.</summary>
        Weakened = 3,

        /// <summary>The test could not run or gave no usable answer. Reported, never acted on: unknown is not proof.</summary>
        Untestable = 4
    }
}
