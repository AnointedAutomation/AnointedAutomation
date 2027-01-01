// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// The result of examining a claim against a ledger: agreement, contradiction, unfalsifiability from inside
    /// the universe, or no applicable foundation.
    /// </summary>
    public enum ClaimVerdict
    {
        /// <summary>An applicable foundation agrees with the claim.</summary>
        Consistent,

        /// <summary>An applicable foundation contradicts the claim.</summary>
        Contradicts,

        /// <summary>No proposition the claim touches can be observed from inside the universe.</summary>
        Unfalsifiable,

        /// <summary>The claim is testable in principle, but no applicable foundation bears on it.</summary>
        Undetermined
    }
}
