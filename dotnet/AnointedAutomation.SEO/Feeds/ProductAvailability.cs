// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Feeds
{

    /// <summary>
    /// Availability of a product. <see cref="None"/> is the undetermined value (the enum convention for value 0).
    /// </summary>
    public enum ProductAvailability
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Available to ship now.</summary>
        InStock = 1,

        /// <summary>Not available.</summary>
        OutOfStock = 2,

        /// <summary>Can be ordered before release.</summary>
        Preorder = 3,

        /// <summary>Can be ordered, ships later.</summary>
        Backorder = 4,

        /// <summary>Stock status is not known; the feed says <c>unknown</c>.</summary>
        Unknown = 5
    }
}
