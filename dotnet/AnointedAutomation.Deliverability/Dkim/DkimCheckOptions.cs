// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Deliverability.Dkim
{
    /// <summary>
    /// Options for <see cref="DkimChecker"/>. DKIM keys cannot be found without a selector, so the caller passes the
    /// selectors it signs with; common-selector discovery is opt-in and off by default, because a probe of names the
    /// sender does not use is a guess.
    /// </summary>
    public sealed class DkimCheckOptions
    {
        /// <summary>
        /// When true, an empty selector list probes <see cref="DkimChecker.CommonSelectors"/>. A discovered selector
        /// that has no record produces no finding, unlike a selector the caller asked for.
        /// </summary>
        public bool DiscoverCommonSelectors { get; init; }
    }
}
