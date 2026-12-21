// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Notifications
{
    /// <summary>
    /// Where the resolved channel came from, or that none is eligible.
    /// </summary>
    public enum RouteOutcome
    {
        /// <summary>
        /// The outcome is not determined.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// The channel came from the recipient's preferred list.
        /// </summary>
        Preferred,

        /// <summary>
        /// The channel came from the caller's fallback list.
        /// </summary>
        Fallback,

        /// <summary>
        /// No channel is eligible.
        /// </summary>
        NoEligibleChannel
    }
}
