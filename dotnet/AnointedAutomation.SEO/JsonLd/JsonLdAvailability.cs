// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{
    /// <summary>The schema.org <c>availability</c> values Google accepts on an offer.</summary>
    public static class JsonLdAvailability
    {
        /// <summary>Back ordered.</summary>
        public const string BackOrder = "https://schema.org/BackOrder";

        /// <summary>In stock.</summary>
        public const string InStock = "https://schema.org/InStock";

        /// <summary>In store only.</summary>
        public const string InStoreOnly = "https://schema.org/InStoreOnly";

        /// <summary>Limited availability.</summary>
        public const string LimitedAvailability = "https://schema.org/LimitedAvailability";

        /// <summary>Available online only.</summary>
        public const string OnlineOnly = "https://schema.org/OnlineOnly";

        /// <summary>Out of stock.</summary>
        public const string OutOfStock = "https://schema.org/OutOfStock";

        /// <summary>Available for pre-order.</summary>
        public const string PreOrder = "https://schema.org/PreOrder";

        /// <summary>Sold out.</summary>
        public const string SoldOut = "https://schema.org/SoldOut";
    }
}
