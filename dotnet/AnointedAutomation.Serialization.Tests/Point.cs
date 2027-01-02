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

    public struct Point
    {
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Label { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int X { get; set; }
    }
}
