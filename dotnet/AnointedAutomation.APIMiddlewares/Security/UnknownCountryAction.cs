// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;

namespace AnointedAutomation.APIMiddleware.Security
{

    /// <summary>What to do when the country of a request cannot be determined.</summary>
    public enum UnknownCountryAction
    {
        /// <summary>Block the request.</summary>
        Block = 1,

        /// <summary>Let the request through.</summary>
        Allow = 2
    }
}
