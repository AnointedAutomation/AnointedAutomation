// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Runtime.Serialization;
using AnointedAutomation.Serialization.Newtonsoft;
using Newtonsoft.Json;
using Xunit;

namespace AnointedAutomation.Serialization.Tests
{

    public class EnumHolder
    {
        [JsonProperty(Order = 1)]
        [JsonConverter(typeof(TolerantEnumConverter))]
        public Status? Maybe { get; set; }

        [JsonProperty(Order = 0)]
        [JsonConverter(typeof(TolerantEnumConverter))]
        public Status Plain { get; set; }
    }
}
