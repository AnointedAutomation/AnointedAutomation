// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The safe-call markers as they are stored in <c>Resources/secret-safe-calls.json</c>.
    /// </summary>
    internal sealed class SecretSafeCallSet
    {
        /// <summary>
        /// What the markers are for, written for a person reading the data file.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// The calls that hash, fingerprint, mask or otherwise remove the value of their argument.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [JsonPropertyName("safe-calls")]
        public List<string> SafeCalls { get; set; } = new List<string>();

        /// <summary>
        /// The version of the marker data.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [JsonPropertyName("version")]
        public int Version { get; set; }
    }
}
