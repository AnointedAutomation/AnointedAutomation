// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify checkout shipping rate.</summary>
public class CheckoutShippingRate
{
    /// <summary>Initializes a new instance of the <see cref="CheckoutShippingRate"/> class.</summary>
    public CheckoutShippingRate()
    {

    }

    /// <summary>Gets or sets the checkout.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(6)]
    [JsonProperty("checkout", Order = 6)]
    public CheckoutShippingRatePrices? Checkout { get; set; }

    /// <summary>
    /// As of 2019-01-21, the type of this property is unknown. In Shopify's documentation, it only appears as a null value.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("deliveryRange", Order = 5)]
    public object? DeliveryRange { get; set; }

    /// <summary>Gets or sets the handle.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("handle", Order = 1)]
    public string? Handle { get; set; }

    /// <summary>Gets or sets the ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("id", Order = 0)]
    public string? Id { get; set; }

    /// <summary>Gets or sets the phone required.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("phoneRequired", Order = 4)]
    public bool PhoneRequired { get; set; }

    /// <summary>Gets or sets the price.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("price", Order = 2)]
    public string? Price { get; set; }

    /// <summary>Gets or sets the title.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("title", Order = 3)]
    public string? Title { get; set; }
}