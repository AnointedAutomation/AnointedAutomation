// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using AnointedAutomation.Serialization.Newtonsoft;
using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Apple
{

    /// <summary>
    /// Apple's <c>real_user_status</c> values. The numbering is Apple's own (0 is Unsupported, not an
    /// unknown placeholder), so the values must not be renumbered.
    /// </summary>
    public enum AppleRealUserStatus
    {
        /// <summary>The platform does not support the indicator.</summary>
        Unsupported = 0,

        /// <summary>Apple could not determine whether the user is real.</summary>
        Unknown = 1,

        /// <summary>The user is likely real.</summary>
        LikelyReal = 2
    }
}
