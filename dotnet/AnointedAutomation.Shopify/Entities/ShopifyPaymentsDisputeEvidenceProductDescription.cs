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
    /// <summary>Gets or sets the product name.</summary>
    [JsonProperty("Product name")]
    public string? ProductName { get; set; }
    /// <summary>Gets or sets the title.</summary>
    public string? Title { get; set; }
    /// <summary>Gets or sets the price.</summary>
    public string? Price { get; set; }
    /// <summary>Gets or sets the quantity.</summary>
    public string? Quantity { get; set; }

    /// <summary>Gets or sets the product description.</summary>
    [JsonProperty("Product Description")]
    public string? ProductDescription { get; set; }
}