// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AnointedAutomation.Serialization.Wire;
using Xunit;

namespace AnointedAutomation.Serialization.Tests.Wire
{

    /// <summary>A DTO that wrongly pins a wire name.</summary>
    public class WirePinnedDto
    {
        /// <summary>Pinned member.</summary>
        [JsonPropertyName("pinned")]
        public string Foo { get; set; } = string.Empty;
    }
}
