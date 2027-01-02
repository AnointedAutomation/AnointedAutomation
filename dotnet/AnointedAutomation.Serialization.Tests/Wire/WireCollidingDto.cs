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

    /// <summary>A DTO whose two members render to one vendor key.</summary>
    public class WireCollidingDto
    {
        /// <summary>First member.</summary>
        public string OrderId { get; set; } = string.Empty;

        /// <summary>Second member, same snake_case rendering.</summary>
        public string Order_id { get; set; } = string.Empty;
    }
}
