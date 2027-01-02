// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Apple
{

    /// <summary>The <c>name</c> member of Apple's first-consent <see cref="AppleUser"/> object.</summary>
    public class AppleUserName
    {
        /// <summary>Given name.</summary>
        [JsonProperty("firstName")]
        public string? FirstName { get; set; }

        /// <summary>Family name.</summary>
        [JsonProperty("lastName")]
        public string? LastName { get; set; }
    }
}
