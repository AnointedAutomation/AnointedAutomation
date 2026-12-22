// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;

namespace AnointedAutomation.Deliverability
{
    internal static class ReportSerialization
    {
        internal sealed class FindingJson
        {
            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string Code { get; set; } = string.Empty;

            [System.Text.Json.Serialization.JsonPropertyOrder(4)]
            public string DocUrl { get; set; } = string.Empty;

            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public string Evidence { get; set; } = string.Empty;

            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public string Message { get; set; } = string.Empty;

            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public string Severity { get; set; } = string.Empty;
        }
    }
}
