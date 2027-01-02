// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.SEO.Feeds
{
    /// <summary>Which feed target's required fields the validator checks.</summary>
    public enum FeedTarget
    {
        /// <summary>OpenAI's flat product upload, which requires brand, seller and country fields.</summary>
        OpenAi,

        /// <summary>Google Merchant Center RSS 2.0, which uses the common offer fields only.</summary>
        Merchant,

        /// <summary>Both targets: the strict union, so one catalog can be published to either.</summary>
        All
    }
}
