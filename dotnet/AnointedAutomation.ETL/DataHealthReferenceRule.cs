// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;


namespace AnointedAutomation.ETL
{

    /// <summary>One reference rule: values of <see cref="FromField"/> must exist in a key field of another object.</summary>
    public sealed class DataHealthReferenceRule
    {
        /// <summary>Gets or sets the referencing field on the health source.</summary>
        [JsonPropertyOrder(0)]
        public string FromField { get; set; } = string.Empty;

        /// <summary>Gets or sets the referenced object name; the recipe object name means the same source.</summary>
        [JsonPropertyOrder(1)]
        public string ToObject { get; set; } = string.Empty;

        /// <summary>Gets or sets the referenced key field.</summary>
        [JsonPropertyOrder(2)]
        public string ToField { get; set; } = string.Empty;
    }

}
