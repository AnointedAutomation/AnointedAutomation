// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The logging markers as they are stored in <c>Resources/logging-markers.json</c>.
    /// </summary>
    internal sealed class LoggingMarkerSet
    {
        /// <summary>
        /// What the markers are for, written for a person reading the data file.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// The methods that write a log line.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        [JsonPropertyName("log-methods")]
        public List<string> LogMethods { get; set; } = new List<string>();

        /// <summary>
        /// The qualifiers a log call goes through, including the logging-library and abstraction names.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [JsonPropertyName("log-prefixes")]
        public List<string> LogPrefixes { get; set; } = new List<string>();

        /// <summary>
        /// The version of the marker data.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [JsonPropertyName("version")]
        public int Version { get; set; }
    }
}
