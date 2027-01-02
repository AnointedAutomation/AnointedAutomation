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

    public class Widget
    {
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int Count { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public DateTime CreatedAt { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonPropertyName("custom_name")]
        public string? Custom { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public int IDNumber { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? Name { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public long? OrderId { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public Point Origin { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public Color Shade { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public List<string>? Tags { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public string? URLValue { get; set; }
    }
}
