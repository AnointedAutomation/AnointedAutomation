// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Feeds
{
    /// <summary>
    /// Physical condition of a product, as both the OpenAI Agentic Commerce Protocol and Google Merchant Center
    /// define it. <see cref="None"/> is the undetermined value (the enum convention for value 0).
    /// </summary>
    public enum ProductCondition
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>A brand new product.</summary>
        New = 1,

        /// <summary>Professionally restored to working order.</summary>
        Refurbished = 2,

        /// <summary>Previously used and sold as is.</summary>
        Used = 3
    }
}
