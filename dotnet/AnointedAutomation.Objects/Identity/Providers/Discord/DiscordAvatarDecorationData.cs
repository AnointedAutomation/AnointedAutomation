// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Discord
{

    /// <summary>Discord "Avatar Decoration Data Structure".</summary>
    public class DiscordAvatarDecorationData
    {
        /// <summary>The avatar decoration hash.</summary>
        [JsonProperty("asset")]
        public string? Asset { get; set; }

        /// <summary>The id (snowflake) of the avatar decoration's SKU.</summary>
        [JsonProperty("sku_id")]
        public string? SkuId { get; set; }
    }
}
