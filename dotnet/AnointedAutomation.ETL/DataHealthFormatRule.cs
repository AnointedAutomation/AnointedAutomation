// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;


namespace AnointedAutomation.ETL
{
    /// <summary>A regex format rule applied to one field of the health source.</summary>
    public sealed class DataHealthFormatRule
    {
        /// <summary>Gets or sets the field to check.</summary>
        [JsonPropertyOrder(1)]
        public string Field { get; set; } = string.Empty;

        /// <summary>Gets or sets the regular expression the value must match.</summary>
        [JsonPropertyOrder(2)]
        public string Pattern { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable rule id reported for a mismatch.</summary>
        [JsonPropertyOrder(0)]
        public string RuleId { get; set; } = string.Empty;
    }

}
