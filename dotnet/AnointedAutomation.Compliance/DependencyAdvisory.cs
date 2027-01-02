// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One locally known vulnerable dependency range, as stored in <c>Resources/dependency-advisories.json</c>.
    /// </summary>
    internal sealed class DependencyAdvisory
    {
        /// <summary>
        /// The first fixed version: every version below it is affected.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [JsonPropertyName("below")]
        public string Below { get; set; } = string.Empty;

        /// <summary>
        /// The advisory id, for example a CVE number.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// The package the advisory applies to.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [JsonPropertyName("package")]
        public string Package { get; set; } = string.Empty;

        /// <summary>
        /// How serious an affected dependency is.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        [JsonPropertyName("severity")]
        public string Severity { get; set; } = string.Empty;

        /// <summary>
        /// What the advisory is, in one sentence.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        [JsonPropertyName("summary")]
        public string Summary { get; set; } = string.Empty;
    }
}
