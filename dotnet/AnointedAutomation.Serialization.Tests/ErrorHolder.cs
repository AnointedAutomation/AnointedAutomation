// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Runtime.Serialization;
using AnointedAutomation.Serialization.Newtonsoft;
using Newtonsoft.Json;
using Xunit;

namespace AnointedAutomation.Serialization.Tests
{

    public class ErrorHolder
    {
        [JsonProperty(Order = 0)]
        [JsonConverter(typeof(NullOnErrorConverter))]
        public DateTimeOffset? At { get; set; }

        [JsonProperty(Order = 2)]
        [JsonConverter(typeof(NullOnErrorConverter))]
        public int? Number { get; set; }

        [JsonProperty(Order = 3)]
        [JsonConverter(typeof(NullOnErrorConverter))]
        public string? Text { get; set; }

        [JsonProperty(Order = 1)]
        [JsonConverter(typeof(NullOnErrorConverter))]
        public DateTime? When { get; set; }
    }
}
