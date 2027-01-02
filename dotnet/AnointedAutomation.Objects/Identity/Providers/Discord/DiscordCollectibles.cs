// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Discord
{

    /// <summary>Discord "Collectibles Structure": the collectibles the user has, excluding avatar decorations and profile effects.</summary>
    public class DiscordCollectibles
    {
        /// <summary>The user's nameplate.</summary>
        [JsonProperty("nameplate")]
        public DiscordNameplate? Nameplate { get; set; }
    }
}
