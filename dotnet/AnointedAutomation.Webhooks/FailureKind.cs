// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Webhooks
{
    /// <summary>
    /// Why a try failed, from the caller's point of view: worth trying again, or not worth trying again.
    /// </summary>
    public enum FailureKind
    {
        /// <summary>The failure may clear by itself: a timeout, a 5xx, a connection reset.</summary>
        Transient,

        /// <summary>The failure will not clear: a rejected payload, a 4xx, a signature that does not verify.</summary>
        Permanent,
    }
}
