// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;


namespace AnointedAutomation.ETL
{

    /// <summary>One field and weight used to score probable duplicates through Matching.</summary>
    public sealed class DataHealthMatchField
    {
        /// <summary>Gets or sets the field to compare.</summary>
        [JsonPropertyOrder(0)]
        public string Field { get; set; } = string.Empty;

        /// <summary>Gets or sets the field weight greater than zero.</summary>
        [JsonPropertyOrder(1)]
        public double Weight { get; set; }
    }

}
