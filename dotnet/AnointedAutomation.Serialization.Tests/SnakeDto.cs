// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using AnointedAutomation.Serialization.SystemTextJson;
using Xunit;

namespace AnointedAutomation.Serialization.Tests
{

    public class SnakeDto
    {
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? FirstName { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Missing { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public long? OrderId { get; set; }
    }
}
