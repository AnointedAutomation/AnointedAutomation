// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// A third-party SDK found in the project, with the data it is known to collect.
    /// </summary>
    internal sealed class DetectedSdk
    {
        /// <summary>
        /// True when the SDK serves or measures advertising.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool Advertising { get; set; }

        /// <summary>
        /// True when the SDK reports analytics.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool Analytics { get; set; }

        /// <summary>
        /// True when the SDK reports crashes.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool CrashReporting { get; set; }

        /// <summary>
        /// The stable id of the SDK.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// The display name of the SDK.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// The data signals the SDK contributes.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public List<DataSignal> Signals { get; set; } = new List<DataSignal>();
    }
}
