// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Facebook
{

    /// <summary>Graph <c>AgeRange</c>: either bound may be absent.</summary>
    public class FacebookAgeRange
    {
        /// <summary>Upper bound.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("max", Order = 1)]
        public int? Max { get; set; }

        /// <summary>Lower bound.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("min", Order = 0)]
        public int? Min { get; set; }
    }
}
