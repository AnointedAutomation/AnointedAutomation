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
    /// <summary>A typed vendor DTO (hybrid member casing: value types camelCase, references PascalCase).</summary>
    public class WireOrderDto
    {
        /// <summary>Creation time.</summary>
        [JsonPropertyOrder(2)]
        public DateTime createdAt { get; set; }

        /// <summary>Order id.</summary>
        [JsonPropertyOrder(0)]
        public string OrderId { get; set; } = string.Empty;

        /// <summary>Quantity.</summary>
        [JsonPropertyOrder(1)]
        public int quantity { get; set; }
    }
}
