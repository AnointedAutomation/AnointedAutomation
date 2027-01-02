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
    /// The advisory data as it is stored in <c>Resources/dependency-advisories.json</c>.
    /// </summary>
    internal sealed class DependencyAdvisorySet
    {
        /// <summary>
        /// The advisory ranges.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [JsonPropertyName("advisories")]
        public List<DependencyAdvisory> Advisories { get; set; } = new List<DependencyAdvisory>();

        /// <summary>
        /// What the data is for, written for a person reading the file.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// The version of the advisory data.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [JsonPropertyName("version")]
        public int Version { get; set; }
    }
}
