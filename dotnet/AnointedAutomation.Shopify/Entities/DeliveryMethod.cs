// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify delivery method.</summary>
public class DeliveryMethod
{
    /// <summary>
    /// The additional information to consider when performing the delivery.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("additional_information", Order = 3)]
    public DeliveryMethodAdditionalInformation? AdditionalInformation { get; set; }

    /// <summary>
    /// The branded promise that was presented to the customer during checkout. For example, "Shop Promise".
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("branded_promise", Order = 2)]
    public DeliveryMethodBrandedPromise? BrandedPromise { get; set; }

    /// <summary>
    /// The ID of the delivery method.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("id", Order = 0)]
    public long? Id { get; set; }

    /// <summary>
    /// The type of delivery method. Valid values.
    /// <br>local: A delivery to a customer's doorstep</br>
    /// <br>none: No delivery method</br>
    /// <br>pick_up: A delivery that a customer picks up at your retail store, curbside, or any location that you choose</br>
    /// <br>retail: A delivery to a retail store</br>
    /// <br>shipping: A delivery to a customer using a shipping carrier</br>
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("method_type", Order = 1)]
    public string? MethodType { get; set; }

    /// <summary>
    /// A reference to the shipping method.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("service_code", Order = 4)]
    public string? ServiceCode { get; set; }

    /// <summary>
    /// The promise provider data associated with the delivery promise.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("source_reference", Order = 5)]
    public string? SourceReference { get; set; }
}
