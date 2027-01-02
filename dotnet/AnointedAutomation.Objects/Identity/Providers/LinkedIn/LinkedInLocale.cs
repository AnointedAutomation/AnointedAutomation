// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AnointedAutomation.Objects.LinkedIn
{

    /// <summary>A LinkedIn member locale.</summary>
    public class LinkedInLocale
    {
        /// <summary>The country code (e.g. <c>US</c>).</summary>
        [JsonProperty("country")]
        public string? Country { get; set; }

        /// <summary>The language code (e.g. <c>en</c>).</summary>
        [JsonProperty("language")]
        public string? Language { get; set; }
    }
}
