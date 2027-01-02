// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Redirects;

using static AnointedAutomation.SEO.Llms.WebUrls;

namespace AnointedAutomation.SEO.Meta
{
    /// <summary>
    /// Thresholds and requirements for <see cref="MetaChecker"/>. The length defaults follow Google's common guidance:
    /// about 60 characters for a title and 155 for a description.
    /// </summary>
    [System.Runtime.Serialization.DataContract]
    public sealed class MetaCheckOptions
    {
        /// <summary>Longest recommended description. Default 155.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [System.Runtime.Serialization.DataMember(Order = 2)]
        public int descriptionMaxLength { get; set; } = 155;

        /// <summary>Shortest recommended description. Default 70.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [System.Runtime.Serialization.DataMember(Order = 3)]
        public int descriptionMinLength { get; set; } = 70;

        /// <summary>Require <c>og:title</c>, <c>og:description</c> and <c>og:image</c>. Default true.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [System.Runtime.Serialization.DataMember(Order = 4)]
        public bool requireOpenGraph { get; set; } = true;

        /// <summary>Report a missing Twitter card as a warning instead of info. Default false.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [System.Runtime.Serialization.DataMember(Order = 5)]
        public bool requireTwitterCard { get; set; }

        /// <summary>Longest recommended title. Default 60.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [System.Runtime.Serialization.DataMember(Order = 0)]
        public int titleMaxLength { get; set; } = 60;

        /// <summary>Shortest recommended title. Default 30.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [System.Runtime.Serialization.DataMember(Order = 1)]
        public int titleMinLength { get; set; } = 30;
    }
}
