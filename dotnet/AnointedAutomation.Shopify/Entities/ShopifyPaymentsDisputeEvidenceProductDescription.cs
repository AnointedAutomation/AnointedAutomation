// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify shopify payments dispute evidence product description.</summary>
public class ShopifyPaymentsDisputeEvidenceProductDescription
{
    /// <summary>Gets or sets the price.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [Newtonsoft.Json.JsonProperty(Order = 2)]
    public string? Price { get; set; }
    /// <summary>Gets or sets the product description.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("Product Description", Order = 4)]
    public string? ProductDescription { get; set; }
    /// <summary>Gets or sets the product name.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("Product name", Order = 0)]
    public string? ProductName { get; set; }
    /// <summary>Gets or sets the quantity.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [Newtonsoft.Json.JsonProperty(Order = 3)]
    public string? Quantity { get; set; }

    /// <summary>Gets or sets the title.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [Newtonsoft.Json.JsonProperty(Order = 1)]
    public string? Title { get; set; }
}