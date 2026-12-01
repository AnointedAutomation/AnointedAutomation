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

    /// <summary>Gets or sets the ID.</summary>
    [JsonProperty("id")]
    public string? Id { get; set; }

    /// <summary>Gets or sets the handle.</summary>
    [JsonProperty("handle")]
    public string? Handle { get; set; }

    /// <summary>Gets or sets the price.</summary>
    [JsonProperty("price")]
    public string? Price { get; set; }

    /// <summary>Gets or sets the title.</summary>
    [JsonProperty("title")]
    public string? Title { get; set; }

    /// <summary>Gets or sets the phone required.</summary>
    [JsonProperty("phoneRequired")]
    public bool PhoneRequired { get; set; }

    /// <summary>
    /// As of 2019-01-21, the type of this property is unknown. In Shopify's documentation, it only appears as a null value.
    /// </summary>
    [JsonProperty("deliveryRange")]
    public object? DeliveryRange { get; set; }

    /// <summary>Gets or sets the checkout.</summary>
    [JsonProperty("checkout")]
    public CheckoutShippingRatePrices? Checkout { get; set; }
}