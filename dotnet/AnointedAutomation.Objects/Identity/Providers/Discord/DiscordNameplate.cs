// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Discord
{

    /// <summary>Discord "Nameplate Structure".</summary>
    public class DiscordNameplate
    {
        /// <summary>The path to the nameplate asset.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("asset", Order = 1)]
        public string? Asset { get; set; }

        /// <summary>The label of this nameplate (currently unused).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("label", Order = 2)]
        public string? Label { get; set; }

        /// <summary>The background color of the nameplate (crimson, berry, sky, teal, forest, bubble_gum, violet, cobalt, clover, lemon, white).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("palette", Order = 3)]
        public string? Palette { get; set; }

        /// <summary>The id (snowflake) of the nameplate SKU.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("sku_id", Order = 0)]
        public string? SkuId { get; set; }
    }
}
