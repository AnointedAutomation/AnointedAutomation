// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Facebook
{

    /// <summary>One <c>granular_scopes</c> entry of <c>/debug_token</c>: <c>{ scope, target_ids }</c>.</summary>
    public class FacebookGranularScope
    {
        /// <summary>The permission name.</summary>
        [JsonProperty("scope")]
        public string? Scope { get; set; }

        /// <summary>Object ids the permission is limited to; absent means all.</summary>
        [JsonProperty("target_ids")]
        public List<string>? TargetIds { get; set; }
    }
}
