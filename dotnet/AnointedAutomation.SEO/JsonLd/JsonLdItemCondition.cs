// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>The schema.org <c>itemCondition</c> values Google accepts on an offer.</summary>
    public static class JsonLdItemCondition
    {
        /// <summary>A damaged product.</summary>
        public const string DamagedCondition = "https://schema.org/DamagedCondition";

        /// <summary>A new product.</summary>
        public const string NewCondition = "https://schema.org/NewCondition";

        /// <summary>A refurbished product.</summary>
        public const string RefurbishedCondition = "https://schema.org/RefurbishedCondition";

        /// <summary>A used product.</summary>
        public const string UsedCondition = "https://schema.org/UsedCondition";
    }
}
