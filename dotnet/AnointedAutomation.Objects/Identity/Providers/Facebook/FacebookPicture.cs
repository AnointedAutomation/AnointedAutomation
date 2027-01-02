// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Facebook
{

    /// <summary>The <c>picture</c> edge wrapper: Graph nests the picture under <c>data</c>.</summary>
    public class FacebookPicture
    {
        /// <summary>The picture itself.</summary>
        [JsonProperty("data")]
        public FacebookPictureData? Data { get; set; }
    }
}
