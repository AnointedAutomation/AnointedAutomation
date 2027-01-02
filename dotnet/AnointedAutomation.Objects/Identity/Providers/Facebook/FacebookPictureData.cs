// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Facebook
{

    /// <summary>Graph ProfilePictureSource: <c>{ height, width, is_silhouette, url }</c>.</summary>
    public class FacebookPictureData
    {
        /// <summary>Height in pixels.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("height", Order = 0)]
        public int? Height { get; set; }

        /// <summary>True when this is the default silhouette placeholder.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("is_silhouette", Order = 2)]
        public bool? IsSilhouette { get; set; }

        /// <summary>The picture URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("url", Order = 3)]
        public string? Url { get; set; }

        /// <summary>Width in pixels.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("width", Order = 1)]
        public int? Width { get; set; }
    }
}
