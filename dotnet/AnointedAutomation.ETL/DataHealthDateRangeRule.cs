// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;


namespace AnointedAutomation.ETL
{

    /// <summary>An inclusive date range rule; values outside it are date outliers.</summary>
    public sealed class DataHealthDateRangeRule
    {
        /// <summary>Gets or sets the date field.</summary>
        [JsonPropertyOrder(0)]
        public string Field { get; set; } = string.Empty;

        /// <summary>Gets or sets the inclusive minimum date, or null for no lower bound.</summary>
        [JsonPropertyOrder(1)]
        public DateTimeOffset? Min { get; set; }

        /// <summary>Gets or sets the inclusive maximum date, or null for no upper bound.</summary>
        [JsonPropertyOrder(2)]
        public DateTimeOffset? Max { get; set; }
    }

}
