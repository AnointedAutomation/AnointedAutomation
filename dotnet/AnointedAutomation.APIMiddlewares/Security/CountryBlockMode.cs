// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;

namespace AnointedAutomation.APIMiddleware.Security
{
    /// <summary>Whether the country list is a block list or the only allowed countries.</summary>
    public enum CountryBlockMode
    {
        /// <summary>Requests from a listed country are blocked.</summary>
        Block = 1,

        /// <summary>Only requests from a listed country are allowed.</summary>
        AllowOnly = 2
    }
}
